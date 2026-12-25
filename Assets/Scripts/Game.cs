using System.Collections.Generic;
using UnityEngine;

namespace GravityCourier
{
    public sealed class Game : MonoBehaviour
    {
        const float MaxFuel = 1.5f;        // giây phản lực
        const float ThrustPower = 3f;
        const float PreviewTime = 1.2f;
        const float DragToSpeed = 3f;

        const float PackageScale = 0.9f;   // thân thùng rộng 0.8 đơn vị trong ảnh
        const float ResultDelay = 0.7f;

        enum State { Menu, Aiming, Flying, Ended }

        State state;
        GameUI ui;
        Effects effects;
        bool paused, resultShown, hasLaunched;
        float endedAt;
        FlightResult result;
        int levelIndex;
        Level level;
        Vector2 position, velocity, launch;
        float fuel, flightTime, accumulator, thrustInput;
        bool dragging;
        int aimNotch;
        Vector2 dragStart;
        GameObject[] packages;
        int collected;
        ToonStage stage;
        Camera view;

        void Awake()
        {
            view = Camera.main;
            gameObject.AddComponent<Sound>();
            effects = gameObject.AddComponent<Effects>();
            effects.Init(ToonStage.Load("star"), view);
            ui = gameObject.AddComponent<GameUI>();
            ui.Init(this);
            ToMenu();
        }

        public void ToMenu()
        {
            Resume();
            Load(0);   // menu luôn lấy cảnh màn 1 làm nền
            foreach (GameObject item in packages) item.SetActive(false);
            state = State.Menu;
            ui.ShowMenu();
        }

        /// Vào màn đầu tiên chưa giao được; xong hết thì chơi lại từ màn 1.
        public void PlayNext()
        {
            int index = 0;
            while (index < Level.All.Length - 1 && Progress.Stars(index) >= 0) index++;
            StartLevel(Progress.Stars(index) >= 0 ? 0 : index);
        }

        public void StartLevel(int index)
        {
            Resume();
            Load(index);
            ui.ShowGame(index);
        }

        public void NextLevel() => StartLevel((levelIndex + 1) % Level.All.Length);

        public void Restart()
        {
            paused = false;
            Time.timeScale = 1f;
            ResetShot();
            ui.ShowGame(levelIndex);
        }

        public void Pause()
        {
            if (paused || state == State.Menu || resultShown) return;
            paused = true;
            dragging = false;
            ClearAim();
            Time.timeScale = 0f;
            ui.ShowPause();
        }

        public void Resume()
        {
            if (!paused) return;
            paused = false;
            Time.timeScale = 1f;
            ui.ShowGame(levelIndex);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Load(int index)
        {
            levelIndex = index;
            level = Level.All[index];
            if (stage != null) Destroy(stage.gameObject);
            stage = new GameObject("ToonStage").AddComponent<ToonStage>();
            stage.Init(index);
            view.backgroundColor = stage.SkyColor;
            packages = stage.CreatePackages();
            Sound.Music(stage.Music);
            ResetShot();
        }

        void ResetShot()
        {
            state = State.Aiming;
            resultShown = false;
            effects.Clear();
            dragging = false;
            fuel = MaxFuel;
            collected = 0;
            foreach (GameObject package in packages) package.SetActive(true);
            flightTime = accumulator = 0f;
            ClearAim();
            Vector2 toTarget = level.Planets[level.TargetIndex].Position - level.Planets[level.StartIndex].Position;
            stage.Park(toTarget);
        }

        void ClearAim() => stage.ShowAim(null);

        void Update()
        {
            view.orthographicSize = Mathf.Max(5.4f, 9.6f / view.aspect);
            Animate();
            if (state == State.Menu) return;

            if (Input.GetKeyDown(KeyCode.Escape)) { if (paused) Resume(); else Pause(); return; }
            if (paused) return;
            if (Input.GetKeyDown(KeyCode.R)) { Restart(); return; }
            if (state == State.Ended && result == FlightResult.Delivered && Input.GetKeyDown(KeyCode.N))
            {
                NextLevel();
                return;
            }

            if (state == State.Aiming) Aim();
            else if (state == State.Flying) Fly();
            else if (!resultShown && Time.time - endedAt >= ResultDelay)
            {
                resultShown = true;
                ui.ShowResult(result, GravitySim.Count(collected), levelIndex == Level.All.Length - 1);
            }

            ui.UpdateHud(collected, fuel / MaxFuel);
            ui.ShowHint(!hasLaunched);
        }

        void Aim()
        {
            Vector2 mouse = view.ScreenToWorldPoint(Input.mousePosition);
            if (Input.GetMouseButtonDown(0) && !ui.PointerOverUI(Input.mousePosition)) { dragging = true; dragStart = mouse; }
            if (!dragging) return;

            // Kéo ngược như bắn ná.
            Vector2 pull = dragStart - mouse;
            float speed = Mathf.Min(pull.magnitude * DragToSpeed, GravitySim.MaxLaunch);
            bool strongEnough = speed >= GravitySim.MinLaunch;
            launch = pull.normalized * speed;

            // kéo căng thêm một nấc thì kêu tách một tiếng
            int notch = strongEnough ? Mathf.FloorToInt(speed / 0.7f) : 0;
            if (notch != aimNotch && notch > 0) Sound.Play("tick", 0.25f, 0f, notch);
            aimNotch = notch;

            if (strongEnough) DrawPreview();
            else ClearAim();

            if (!Input.GetMouseButtonUp(0)) return;
            dragging = false;
            if (!strongEnough) return;
            Shoot(launch);
        }

        void Shoot(Vector2 initial)
        {
            ClearAim();
            position = GravitySim.LaunchPosition(level, initial);
            velocity = initial;
            state = State.Flying;
            hasLaunched = true;
            stage.Launch(position);
            Sound.Play("launch", 0.7f);
        }

        void DrawPreview()
        {
            Vector2 p = GravitySim.LaunchPosition(level, launch);
            Vector2 v = launch;
            stage.Park(launch);
            var points = new List<Vector3> { p };
            for (float t = 0f; t < PreviewTime; t += GravitySim.Step)
            {
                FlightResult step = GravitySim.Advance(level, ref p, ref v, Vector2.zero);
                points.Add(p);
                if (step != FlightResult.Flying) break;
            }
            stage.ShowAim(points);
        }

        void Fly()
        {
            thrustInput = Input.GetAxisRaw("Horizontal");
            accumulator += Mathf.Min(Time.deltaTime, 0.1f);
            while (accumulator >= GravitySim.Step && state == State.Flying)
            {
                accumulator -= GravitySim.Step;
                Vector2 thrust = Vector2.zero;
                if (thrustInput != 0f && fuel > 0f)
                {
                    Vector2 right = new Vector2(velocity.y, -velocity.x).normalized;
                    thrust = right * (thrustInput * ThrustPower);
                    fuel = Mathf.Max(0f, fuel - GravitySim.Step);
                }

                result = GravitySim.Advance(level, ref position, ref velocity, thrust);
                flightTime += GravitySim.Step;
                int before = collected;
                collected = GravitySim.Collect(level, position, collected);
                for (int i = 0; i < packages.Length; i++)
                    if (((collected ^ before) & (1 << i)) != 0)
                    {
                        effects.Burst(level.Packages[i], Color.white, 12, 3.5f);
                        // mỗi thùng nhặt được cao hơn thùng trước một bậc
                        Sound.Play("pickup", 0.7f, 0f, (GravitySim.Count(collected) - 1) * 2f);
                    }
                for (int i = 0; i < packages.Length; i++) packages[i].SetActive((collected & (1 << i)) == 0);
                if (result == FlightResult.Flying && flightTime >= GravitySim.MaxFlightTime) result = FlightResult.Lost;
                if (result != FlightResult.Flying) End();
            }
            bool boosting = thrustInput != 0f && fuel > 0f;
            if (state != State.Flying) return;
            stage.Fly(position, velocity, boosting);
            Sound.Engine(velocity.magnitude, boosting);
        }

        void End()
        {
            state = State.Ended;
            endedAt = Time.time;
            bool wokeUp = stage.Finish(result, position);
            Sound.Play(result == FlightResult.Delivered ? "deliver" : result == FlightResult.Crashed ? "crash" : "lost", 0.8f);
            if (wokeUp) Sound.Play("grumble", 0.8f, 0.3f);
            if (result == FlightResult.Delivered)
            {
                Progress.Save(levelIndex, GravitySim.Count(collected));
                effects.Burst(position, Color.white, 36, 5f);
            }
            else if (result == FlightResult.Crashed)
            {
                effects.Burst(position, new Color(1f, 0.45f, 0.2f), 24, 5f);
                effects.Shake(0.35f);
            }
        }

        void Animate()
        {
            for (int i = 0; i < packages.Length; i++)
            {
                float phase = Time.time * 2f + i * 2f;
                packages[i].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * 12f);
                packages[i].transform.localScale = Vector3.one * (PackageScale * (1f + Mathf.Sin(phase * 1.5f) * 0.08f));
            }
        }
    }
}

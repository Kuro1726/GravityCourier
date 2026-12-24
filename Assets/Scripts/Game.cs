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

        const float ResultDelay = 0.7f;

        enum State { Menu, Aiming, Flying, Ended }

        readonly List<GameObject> levelObjects = new List<GameObject>();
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
        Vector2 dragStart;
        Transform courier;
        GameObject[] packages;
        int collected;
        LineRenderer aimLine;
        Sprite glow, ring, box, star;
        Sprite[][] planetArt;
        Transform targetRing;
        SpriteRenderer flame;
        // Màn 1 dùng phong cách mới do ToonStage vẽ; các màn khác giữ nguyên.
        bool toon;
        ToonStage stage;
        GameObject classicSky;
        Sprite parcel, sparkle;
        Color classicBackground;
        TrailRenderer trail;
        Camera view;

        void Awake()
        {
            view = Camera.main;
            glow = Art.Glow();
            ring = Art.Ring();
            box = Art.Package();
            star = Art.Planet(Color.white, 0);
            planetArt = new Sprite[Level.All.Length][];
            classicBackground = view.backgroundColor;
            classicSky = new GameObject("ClassicSky");
            CreateStars();
            parcel = ToonStage.Load("parcel");
            sparkle = ToonStage.Load("star");
            stage = new GameObject("ToonStage").AddComponent<ToonStage>();
            stage.Init(Level.All[0]);
            CreateCourier();
            aimLine = new GameObject("AimLine").AddComponent<LineRenderer>();
            aimLine.material = new Material(Shader.Find("Sprites/Default"));
            aimLine.startWidth = 0.08f;
            aimLine.endWidth = 0.01f;
            aimLine.startColor = new Color(0.6f, 0.95f, 1f, 0.9f);
            aimLine.endColor = new Color(0.6f, 0.95f, 1f, 0f);
            aimLine.sortingOrder = 2;
            effects = gameObject.AddComponent<Effects>();
            effects.Init(glow, view);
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
            foreach (GameObject item in levelObjects) Destroy(item);
            levelObjects.Clear();

            toon = index == 0;
            ui.SetToon(toon);
            classicSky.SetActive(!toon);
            stage.gameObject.SetActive(toon);
            courier.gameObject.SetActive(!toon);
            effects.SetSprite(toon ? sparkle : glow);
            view.backgroundColor = toon ? new Color(0.106f, 0.129f, 0.376f) : classicBackground;

            targetRing = null;
            if (planetArt[index] == null) planetArt[index] = new Sprite[level.Planets.Length];
            for (int i = 0; !toon && i < level.Planets.Length; i++)
            {
                Planet planet = level.Planets[i];
                Color color = i == level.StartIndex ? new Color(0.25f, 0.72f, 0.48f)
                    : i == level.TargetIndex ? new Color(0.3f, 0.55f, 0.95f)
                    : new Color(0.8f, 0.36f, 0.3f);
                if (planetArt[index][i] == null) planetArt[index][i] = Art.Planet(color, index * 5 + i + 1);
                AddToLevel("Halo", glow, planet.Position, planet.Radius * 3.4f, new Color(color.r, color.g, color.b, 0.45f), 0);
                AddToLevel("Planet", planetArt[index][i], planet.Position, planet.Radius * 2f, Color.white, 1);
                if (i == level.TargetIndex)
                    targetRing = AddToLevel("Ring", ring, planet.Position, planet.Radius * 2f + 0.7f, new Color(1f, 0.82f, 0.25f), 2);
            }

            packages = new GameObject[level.Packages.Length];
            for (int i = 0; i < packages.Length; i++)
                packages[i] = AddToLevel("Package", toon ? parcel : box, level.Packages[i], PackageSize, Color.white, 3).gameObject;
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
            foreach (GameObject box in packages) box.SetActive(true);
            flightTime = accumulator = 0f;
            ClearAim();
            Vector2 toTarget = level.Planets[level.TargetIndex].Position - level.Planets[level.StartIndex].Position;
            courier.position = GravitySim.LaunchPosition(level, toTarget);
            Face(toTarget);
            flame.enabled = false;
            trail.emitting = false;
            trail.Clear();
            if (toon) stage.Park(toTarget);
        }

        // thân thùng của parcel rộng 0.8 đơn vị, box rộng 1 đơn vị
        float PackageSize => toon ? 0.9f : GravitySim.PackageRadius * 1.3f;

        void ClearAim()
        {
            aimLine.positionCount = 0;
            if (toon) stage.ShowAim(null);
        }

        void Update()
        {
            // màn hoạt hình phóng gần hơn một chút để nhân vật và nhà cửa đủ to
            view.orthographicSize = toon ? Mathf.Max(5.4f, 9.6f / view.aspect) : Mathf.Max(6.5f, 11f / view.aspect);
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
            if (toon) stage.Launch(position);
            else effects.Burst(position, new Color(1f, 0.7f, 0.35f), 14, 2.5f);
            courier.position = position;
            trail.Clear();
            trail.emitting = true;
        }

        void DrawPreview()
        {
            Vector2 p = GravitySim.LaunchPosition(level, launch);
            Vector2 v = launch;
            courier.position = p;
            Face(launch);
            if (toon) stage.Park(launch);
            var points = new List<Vector3> { p };
            for (float t = 0f; t < PreviewTime; t += GravitySim.Step)
            {
                FlightResult step = GravitySim.Advance(level, ref p, ref v, Vector2.zero);
                points.Add(p);
                if (step != FlightResult.Flying) break;
            }
            if (toon) { stage.ShowAim(points); return; }
            aimLine.positionCount = points.Count;
            aimLine.SetPositions(points.ToArray());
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
                        effects.Burst(level.Packages[i], toon ? Color.white : new Color(1f, 0.82f, 0.3f), toon ? 12 : 22, 3.5f);
                for (int i = 0; i < packages.Length; i++) packages[i].SetActive((collected & (1 << i)) == 0);
                if (result == FlightResult.Flying && flightTime >= GravitySim.MaxFlightTime) result = FlightResult.Lost;
                if (result != FlightResult.Flying) End();
            }
            courier.position = position;
            Face(velocity);
            flame.enabled = state == State.Flying;
            bool boosting = thrustInput != 0f && fuel > 0f;
            flame.color = boosting ? new Color(0.5f, 0.85f, 1f, 0.95f) : new Color(1f, 0.55f, 0.15f, 0.8f);
            flame.transform.localScale = new Vector3(0.35f, (boosting ? 0.85f : 0.55f) + Mathf.Sin(Time.time * 40f) * 0.08f, 1f);
            if (toon && state == State.Flying) stage.Fly(position, velocity, boosting);
        }

        void End()
        {
            state = State.Ended;
            endedAt = Time.time;
            trail.emitting = false;
            if (toon) stage.Finish(result, position);
            if (result == FlightResult.Delivered)
            {
                Progress.Save(levelIndex, GravitySim.Count(collected));
                effects.Burst(position, toon ? Color.white : new Color(0.45f, 1f, 0.7f), toon ? 36 : 60, 5f);
            }
            else if (result == FlightResult.Crashed)
            {
                effects.Burst(position, new Color(1f, 0.45f, 0.2f), toon ? 24 : 60, 5f);
                effects.Shake(0.35f);
            }
        }

        void Animate()
        {
            if (targetRing != null) targetRing.Rotate(0f, 0f, 20f * Time.deltaTime);
            for (int i = 0; i < packages.Length; i++)
            {
                float phase = Time.time * 2f + i * 2f;
                packages[i].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * 12f);
                packages[i].transform.localScale = Vector3.one * (PackageSize * (1f + Mathf.Sin(phase * 1.5f) * 0.08f));
            }
        }

        void Face(Vector2 direction)
        {
            courier.rotation = Quaternion.FromToRotation(Vector3.up, direction);
        }

        void CreateCourier()
        {
            courier = new GameObject("Courier").transform;
            SpriteRenderer body = CreateSprite("Body", Art.Rocket(), Vector2.zero, 0.65f, Color.white, 5);
            body.transform.SetParent(courier, false);
            flame = CreateSprite("Flame", glow, Vector2.zero, 0.5f, Color.white, 4);
            flame.transform.SetParent(courier, false);
            flame.transform.localPosition = new Vector3(0f, -0.38f, 0f);

            trail = courier.gameObject.AddComponent<TrailRenderer>();
            trail.material = new Material(Shader.Find("Sprites/Default"));
            trail.time = 1.2f;
            trail.startWidth = 0.14f;
            trail.endWidth = 0f;
            trail.startColor = new Color(1f, 0.75f, 0.4f, 0.7f);
            trail.endColor = new Color(1f, 0.4f, 0.3f, 0f);
            trail.sortingOrder = 3;
            trail.emitting = false;
        }

        void CreateStars()
        {
            var random = new System.Random(7);
            float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);

            CreateSprite("Nebula", glow, new Vector2(-4f, 2.5f), 14f, new Color(0.35f, 0.2f, 0.7f, 0.2f), -12).transform.SetParent(classicSky.transform);
            CreateSprite("Nebula", glow, new Vector2(6f, -3f), 12f, new Color(0.1f, 0.45f, 0.6f, 0.18f), -12).transform.SetParent(classicSky.transform);
            for (int i = 0; i < 220; i++)
            {
                var at = new Vector2(Next(-14f, 14f), Next(-9f, 9f));
                float size = i < 12 ? Next(0.09f, 0.14f) : Next(0.02f, 0.06f);
                CreateSprite("Star", i < 12 ? glow : star, at, i < 12 ? size * 2.5f : size, new Color(0.85f, 0.9f, 1f, Next(0.25f, 0.9f)), -10).transform.SetParent(classicSky.transform);
            }
        }

        Transform AddToLevel(string name, Sprite sprite, Vector2 at, float size, Color color, int order)
        {
            SpriteRenderer renderer = CreateSprite(name, sprite, at, size, color, order);
            levelObjects.Add(renderer.gameObject);
            return renderer.transform;
        }

        static SpriteRenderer CreateSprite(string name, Sprite sprite, Vector2 at, float size, Color color, int order)
        {
            var item = new GameObject(name);
            item.transform.position = at;
            item.transform.localScale = Vector3.one * size;
            var renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}

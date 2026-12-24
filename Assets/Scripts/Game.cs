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
        SpriteRenderer flame, body;
        // Màn 1 đang thử phong cách hoạt hình; các màn khác giữ nguyên.
        bool toon;
        GameObject classicSky, toonSky;
        Sprite rocket, parcel, homePlanet, targetPlanet, toonFlame;
        Sprite[] faces;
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
            CreateToonArt();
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
            Load(0);
            ToMenu();
        }

        public void ToMenu()
        {
            Resume();
            ResetShot();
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
            aimLine.positionCount = 0;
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
            toonSky.SetActive(toon);
            view.backgroundColor = toon ? ToonArt.Sky : classicBackground;
            flame.sprite = toon ? toonFlame : glow;
            flame.transform.localPosition = new Vector3(toon ? -0.25f : 0f, toon ? -0.55f : -0.38f, 0f);
            body.transform.localScale = Vector3.one * (toon ? 1.05f : 0.65f);
            aimLine.startWidth = toon ? 0.13f : 0.08f;

            if (planetArt[index] == null) planetArt[index] = new Sprite[level.Planets.Length];
            for (int i = 0; i < level.Planets.Length; i++)
            {
                Planet planet = level.Planets[i];
                if (toon)
                {
                    bool target = i == level.TargetIndex;
                    // sprite rộng 4 đơn vị với bán kính 1, nên cỡ chính là bán kính
                    AddToLevel("Planet", target ? targetPlanet : homePlanet, planet.Position, planet.Radius, Color.white, 1);
                    if (target)
                        targetRing = AddToLevel("Ring", ring, planet.Position, planet.Radius * 2f + 1.5f, ToonArt.Hex("ffd84d"), 0);
                    continue;
                }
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
            aimLine.positionCount = 0;
            Vector2 toTarget = level.Planets[level.TargetIndex].Position - level.Planets[level.StartIndex].Position;
            courier.position = GravitySim.LaunchPosition(level, toTarget);
            Face(toTarget);
            flame.enabled = false;
            trail.emitting = false;
            trail.Clear();
            SetFace(ToonArt.Mood.Normal);
        }

        // parcel rộng 1.2 đơn vị, box rộng 1 đơn vị
        float PackageSize => GravitySim.PackageRadius * (toon ? 1.7f : 1.3f);

        void SetFace(ToonArt.Mood mood) => body.sprite = toon ? faces[(int)mood] : rocket;

        void Update()
        {
            // màn hoạt hình phóng gần hơn một chút để nhân vật và nhà cửa đủ to
            view.orthographicSize = toon ? Mathf.Max(5.6f, 9.6f / view.aspect) : Mathf.Max(6.5f, 11f / view.aspect);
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
            else aimLine.positionCount = 0;

            if (!Input.GetMouseButtonUp(0)) return;
            dragging = false;
            if (!strongEnough) return;
            aimLine.positionCount = 0;
            position = GravitySim.LaunchPosition(level, launch);
            velocity = launch;
            state = State.Flying;
            hasLaunched = true;
            effects.Burst(position, new Color(1f, 0.7f, 0.35f), 14, 2.5f);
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
            var points = new List<Vector3> { p };
            for (float t = 0f; t < PreviewTime; t += GravitySim.Step)
            {
                FlightResult step = GravitySim.Advance(level, ref p, ref v, Vector2.zero);
                points.Add(p);
                if (step != FlightResult.Flying) break;
            }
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
                        effects.Burst(level.Packages[i], new Color(1f, 0.82f, 0.3f), 22, 3.5f);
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
            if (toon)
            {
                flame.color = boosting ? new Color(0.6f, 0.9f, 1f) : Color.white;
                flame.transform.localScale = Vector3.one * ((boosting ? 0.75f : 0.55f) + Mathf.Sin(Time.time * 40f) * 0.05f);
                if (state == State.Flying) SetFace(boosting ? ToonArt.Mood.Scared : ToonArt.Mood.Normal);
            }
        }

        void End()
        {
            state = State.Ended;
            endedAt = Time.time;
            trail.emitting = false;
            SetFace(result == FlightResult.Delivered ? ToonArt.Mood.Happy : ToonArt.Mood.Scared);
            if (result == FlightResult.Delivered)
            {
                Progress.Save(levelIndex, GravitySim.Count(collected));
                effects.Burst(position, new Color(0.45f, 1f, 0.7f), 60, 5f);
            }
            else if (result == FlightResult.Crashed)
            {
                effects.Burst(position, new Color(1f, 0.45f, 0.2f), 60, 5f);
                effects.Shake(0.35f);
            }
        }

        void Animate()
        {
            targetRing.Rotate(0f, 0f, 20f * Time.deltaTime);
            for (int i = 0; i < packages.Length; i++)
            {
                float phase = Time.time * 2f + i * 2f;
                packages[i].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * 12f);
                packages[i].transform.localScale = Vector3.one * (PackageSize * (1f + Mathf.Sin(phase * 1.5f) * 0.08f));
            }
        }

        void Face(Vector2 direction)
        {
            // Nhân vật chỉ nghiêng theo hướng bay để mặt không bị lộn ngược.
            courier.rotation = toon
                ? Quaternion.Euler(0f, 0f, -direction.normalized.x * 22f)
                : Quaternion.FromToRotation(Vector3.up, direction);
        }

        void CreateCourier()
        {
            courier = new GameObject("Courier").transform;
            rocket = Art.Rocket();
            body = CreateSprite("Body", rocket, Vector2.zero, 0.65f, Color.white, 5);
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

        void CreateToonArt()
        {
            parcel = ToonArt.Parcel();
            homePlanet = ToonArt.HomePlanet();
            targetPlanet = ToonArt.TargetPlanet();
            toonFlame = ToonArt.Flame();
            faces = new[] { ToonArt.Courier(ToonArt.Mood.Normal), ToonArt.Courier(ToonArt.Mood.Happy), ToonArt.Courier(ToonArt.Mood.Scared) };

            toonSky = new GameObject("ToonSky");
            void Put(Sprite sprite, float x, float y, float size, Color color, int order) =>
                CreateSprite("Deco", sprite, new Vector2(x, y), size, color, order).transform.SetParent(toonSky.transform);

            Put(glow, -5f, -5f, 16f, new Color(0.55f, 0.3f, 0.75f, 0.5f), -14);
            Put(glow, 6f, 4f, 14f, new Color(0.2f, 0.55f, 0.8f, 0.45f), -14);

            var random = new System.Random(11);
            float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);
            Sprite sparkle = ToonArt.Sparkle();
            for (int i = 0; i < 90; i++)
            {
                bool big = i < 16;
                Put(big ? sparkle : glow, Next(-12f, 12f), Next(-7f, 7f),
                    big ? Next(0.18f, 0.36f) : Next(0.07f, 0.13f),
                    big ? ToonArt.Hex("ffe9a8") : new Color(1f, 1f, 1f, Next(0.5f, 0.9f)), -12);
            }

            // Vật trang trí ở xa: nhỏ và ngả màu trời để không nhầm với hành tinh có lực hút.
            var haze = new Color(0.72f, 0.7f, 0.95f, 0.85f);
            Put(ToonArt.FarPlanet(ToonArt.Hex("f08a6c"), true), -2.2f, 3.9f, 0.3f, haze, -11);
            Put(ToonArt.FarPlanet(ToonArt.Hex("b98be0"), false), 4.6f, -3.9f, 0.42f, haze, -11);
            Put(ToonArt.FarPlanet(ToonArt.Hex("f5d67a"), false), -9.6f, 2.6f, 0.2f, haze, -11);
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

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

        enum State { Aiming, Flying, Ended }

        readonly List<GameObject> levelObjects = new List<GameObject>();
        State state;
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
        Sprite circle, square;
        Camera view;

        void Awake()
        {
            view = Camera.main;
            circle = CreateCircleSprite(128);
            square = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            courier = CreateCircle("Courier", Vector2.zero, GravitySim.CourierRadius, Color.white, 3).transform;
            aimLine = new GameObject("AimLine").AddComponent<LineRenderer>();
            aimLine.material = new Material(Shader.Find("Sprites/Default"));
            aimLine.startWidth = 0.08f;
            aimLine.endWidth = 0.01f;
            aimLine.sortingOrder = 2;
            Load(0);
        }

        void Load(int index)
        {
            levelIndex = index;
            level = Level.All[index];
            foreach (GameObject item in levelObjects) Destroy(item);
            levelObjects.Clear();

            for (int i = 0; i < level.Planets.Length; i++)
            {
                Planet planet = level.Planets[i];
                if (i == level.TargetIndex)
                    levelObjects.Add(CreateCircle("Ring", planet.Position, planet.Radius + 0.18f, new Color(1f, 0.8f, 0.2f), 0));
                Color color = i == level.StartIndex ? new Color(0.3f, 0.75f, 0.5f)
                    : i == level.TargetIndex ? new Color(0.35f, 0.6f, 0.95f)
                    : new Color(0.75f, 0.35f, 0.35f);
                levelObjects.Add(CreateCircle("Planet", planet.Position, planet.Radius, color, 1));
            }

            packages = new GameObject[level.Packages.Length];
            for (int i = 0; i < packages.Length; i++)
            {
                var box = new GameObject("Package");
                box.transform.position = level.Packages[i];
                box.transform.localScale = Vector3.one * (GravitySim.PackageRadius * 1.2f);
                var renderer = box.AddComponent<SpriteRenderer>();
                renderer.sprite = square;
                renderer.color = new Color(0.85f, 0.6f, 0.35f);
                renderer.sortingOrder = 1;
                packages[i] = box;
                levelObjects.Add(box);
            }
            ResetShot();
        }

        void ResetShot()
        {
            state = State.Aiming;
            dragging = false;
            fuel = MaxFuel;
            collected = 0;
            foreach (GameObject box in packages) box.SetActive(true);
            flightTime = accumulator = 0f;
            aimLine.positionCount = 0;
            Vector2 toTarget = level.Planets[level.TargetIndex].Position - level.Planets[level.StartIndex].Position;
            courier.position = GravitySim.LaunchPosition(level, toTarget);
        }

        void Update()
        {
            view.orthographicSize = Mathf.Max(6.5f, 11f / view.aspect);

            if (Input.GetKeyDown(KeyCode.R)) { ResetShot(); return; }
            if (state == State.Ended && result == FlightResult.Delivered && Input.GetKeyDown(KeyCode.N))
            {
                Load((levelIndex + 1) % Level.All.Length);
                return;
            }

            if (state == State.Aiming) Aim();
            else if (state == State.Flying) Fly();
        }

        void Aim()
        {
            Vector2 mouse = view.ScreenToWorldPoint(Input.mousePosition);
            if (Input.GetMouseButtonDown(0)) { dragging = true; dragStart = mouse; }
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
        }

        void DrawPreview()
        {
            Vector2 p = GravitySim.LaunchPosition(level, launch);
            Vector2 v = launch;
            courier.position = p;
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
                collected = GravitySim.Collect(level, position, collected);
                for (int i = 0; i < packages.Length; i++) packages[i].SetActive((collected & (1 << i)) == 0);
                if (result == FlightResult.Flying && flightTime >= GravitySim.MaxFlightTime) result = FlightResult.Lost;
                if (result != FlightResult.Flying) state = State.Ended;
            }
            courier.position = position;
        }

        void OnGUI()
        {
            GUI.skin.label.fontSize = Mathf.Max(16, Screen.height / 36);
            float line = GUI.skin.label.fontSize * 1.6f;
            GUI.Label(new Rect(16, 10, Screen.width, line), $"Màn {levelIndex + 1}/{Level.All.Length}: {level.Name}");
            GUI.Label(new Rect(16, 10 + line, Screen.width, line), $"Nhiên liệu: {fuel / MaxFuel:P0}");
            GUI.Label(new Rect(16, 10 + line * 2, Screen.width, line), $"Bưu kiện: {GravitySim.Count(collected)}/{level.Packages.Length}");
            GUI.Label(new Rect(16, Screen.height - line - 8, Screen.width, line), "Kéo chuột để ngắm, thả để phóng | A/D: phản lực | R: chơi lại");

            if (state != State.Ended) return;
            string message = result == FlightResult.Delivered ? (GravitySim.Count(collected) == level.Packages.Length
                    ? "Hoàn hảo, đủ hàng! Nhấn N để sang màn kế"
                    : "Đã giao, còn sót hàng. R: thử lại | N: màn kế")
                : result == FlightResult.Crashed ? "Rơi mất hàng rồi. Nhấn R"
                : "Lạc trong vũ trụ. Nhấn R";
            GUI.Label(new Rect(16, 10 + line * 3, Screen.width, line), message);
        }

        GameObject CreateCircle(string name, Vector2 at, float radius, Color color, int order)
        {
            var item = new GameObject(name);
            item.transform.position = at;
            item.transform.localScale = Vector3.one * (radius * 2f);
            var renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = circle;
            renderer.color = color;
            renderer.sortingOrder = order;
            return item;
        }

        static Sprite CreateCircleSprite(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(half - distance)));
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}

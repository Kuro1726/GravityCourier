using System.Collections.Generic;
using UnityEngine;

namespace GravityCourier
{
    /// Phần nhìn của một màn: trời, mây, hành tinh, người nhận và bưu tá đi xe máy bay.
    /// Chỉ hiển thị; luật chơi và vật lý vẫn nằm ở Game và GravitySim.
    public sealed class ToonStage : MonoBehaviour
    {
        const float RiderScale = 0.85f;
        const float TailLength = 1.02f * RiderScale;   // từ tâm xe xuống miệng ống xả
        const float WheelHeight = 0.6f * RiderScale;   // từ tâm xe xuống mặt đất
        const float SettleTime = 0.25f;

        enum Ride { Parked, Flying, Landed, Crashed, Drifting }

        /// Bộ tranh của từng màn. Hành tinh xếp cùng thứ tự với Level.Planets.
        class Theme
        {
            public string Suffix = "", Music, Ambient, Recipient;
            public string[] Planets;
            public float RecipientAngle;
            public Color SkyTop;
        }

        static readonly Theme[] Themes =
        {
            new Theme { Music = "music_lantern", Ambient = "lantern", Recipient = "granny", RecipientAngle = -29f, SkyTop = new Color32(27, 33, 96, 255),
                Planets = new[] { "planet_home", "planet_target" } },
            new Theme { Suffix = "_sea", Music = "music_sea", Ambient = "carp", Recipient = "fisher", RecipientAngle = -32f, SkyTop = new Color32(11, 35, 80, 255),
                Planets = new[] { "planet_home", "planet_sea", "planet_giant" } },
            new Theme { Suffix = "_dusk", Music = "music_dusk", Ambient = "kite", Recipient = "girl", RecipientAngle = -32f, SkyTop = new Color32(53, 24, 92, 255),
                Planets = new[] { "planet_home", "planet_highland", "planet_lava", "planet_ice" } },
        };

        // bán kính hành tinh trong tranh, tính theo đơn vị Unity ở tỉ lệ 1
        static readonly Dictionary<string, float> DrawnRadius = new Dictionary<string, float>
        {
            ["planet_home"] = 1.6f, ["planet_target"] = 1.4f, ["planet_sea"] = 1.2f, ["planet_highland"] = 1.15f,
            ["planet_giant"] = 2.1f, ["planet_lava"] = 1.4f, ["planet_ice"] = 1.5f,
        };

        class Puff { public SpriteRenderer Renderer; public float Age; public Vector2 Velocity; }
        class Lantern { public Transform Transform; public float Speed, Phase, X; }

        readonly List<Puff> puffs = new List<Puff>();
        readonly List<Lantern> lanterns = new List<Lantern>();
        readonly List<SpriteRenderer> aimDots = new List<SpriteRenderer>();
        Transform rider, recipient, pin, cloudsMid, cloudsFront;
        SpriteRenderer body, flame;
        Sprite normal, happy, scared, puffSprite;
        SpriteRenderer[] planets;
        Level level;
        Theme theme;
        int angry;   // hành tinh vừa bị đâm, -1 nếu không có
        Ride ride;
        Vector2 center, surfaceUp;       // vị trí logic và hướng đứng trên mặt đất
        Vector2 heading = Vector2.right;
        Vector2 settleFrom;
        float settle = 1f, nextPuff, landedAt;
        bool boosting;

        public static Sprite Load(string name) => Resources.Load<Sprite>("Toon/" + name);

        public Color SkyColor => theme.SkyTop;
        public string Music => theme.Music;

        public void Init(int index)
        {
            level = Level.All[index];
            theme = Themes[index];
            angry = -1;
            normal = Load("rider_normal");
            happy = Load("rider_happy");
            scared = Load("rider_scared");
            puffSprite = Load("puff");

            Add("Sky", "sky" + theme.Suffix, Vector2.zero, 1f, -20);
            cloudsMid = Add("CloudsMid", "clouds_mid" + theme.Suffix, new Vector2(0f, -5f), 1f, -12).transform;
            cloudsFront = Add("CloudsFront", "clouds_front" + theme.Suffix, new Vector2(0f, -5.7f), 1f, -10).transform;

            var random = new System.Random(4);
            for (int i = 0; i < 11; i++)
            {
                float size = 0.45f + (float)random.NextDouble() * 0.55f;
                var item = Add("Ambient", theme.Ambient, Vector2.zero, size, -15);
                item.color = new Color(1f, 1f, 1f, 0.55f + size * 0.4f);
                lanterns.Add(new Lantern
                {
                    Transform = item.transform,
                    Speed = 0.12f + size * 0.14f,
                    Phase = (float)random.NextDouble() * 20f,
                    X = -10f + 20f * (i + (float)random.NextDouble()) / 11f
                });
            }

            planets = new SpriteRenderer[level.Planets.Length];
            for (int i = 0; i < planets.Length; i++)
                planets[i] = Add("Planet", theme.Planets[i], level.Planets[i].Position, PlanetScale(i), 1);
            recipient = Add("Recipient", theme.Recipient, Vector2.zero, 0.8f, 2).transform;
            pin = Add("Pin", "pin", Vector2.zero, 0.8f, 6).transform;

            rider = new GameObject("Rider").transform;
            rider.SetParent(transform, false);
            flame = Add("Flame", "flame", Vector2.zero, 1f, 4);
            flame.transform.SetParent(rider, false);
            flame.transform.localPosition = new Vector3(-1.28f, -0.28f, 0f);
            body = Add("Body", "rider_normal", Vector2.zero, 1f, 5);
            // tâm vẽ của tranh lệch so với giữa ảnh (0.55, 0.58)
            body.transform.SetParent(rider, false);
            body.transform.localPosition = new Vector3(-0.13f, 0.176f, 0f);
        }

        float PlanetScale(int i) => level.Planets[i].Radius / DrawnRadius[theme.Planets[i]];

        public GameObject[] CreatePackages()
        {
            var packages = new GameObject[level.Packages.Length];
            for (int i = 0; i < packages.Length; i++) packages[i] = Add("Package", "parcel", level.Packages[i], 1f, 3).gameObject;
            return packages;
        }

        /// Đứng chờ trên hành tinh xuất phát, đuôi chạm đất, mũi xe chĩa về hướng sẽ phóng.
        public void Park(Vector2 direction)
        {
            Calm();
            ride = Ride.Parked;
            surfaceUp = direction.normalized;
            center = level.Planets[level.StartIndex].Position;
            body.sprite = normal;
            settle = 1f;
            heading = surfaceUp;
        }

        public void Launch(Vector2 position)
        {
            Settle();
            ride = Ride.Flying;
            center = position;
            nextPuff = 0f;
        }

        public void Fly(Vector2 position, Vector2 velocity, bool thrusting)
        {
            center = position;
            heading = velocity.normalized;
            boosting = thrusting;
            body.sprite = thrusting ? scared : normal;
        }

        /// Trả về true nếu có hành tinh bị đâm tỉnh dậy.
        public bool Finish(FlightResult result, Vector2 position)
        {
            Settle();
            landedAt = Time.time;
            boosting = false;
            if (result == FlightResult.Delivered)
            {
                Planet target = level.Planets[level.TargetIndex];
                ride = Ride.Landed;
                center = target.Position;
                surfaceUp = (position - target.Position).normalized;
                body.sprite = happy;
            }
            else
            {
                ride = result == FlightResult.Crashed ? Ride.Crashed : Ride.Drifting;
                center = position;
                body.sprite = scared;
                if (result == FlightResult.Crashed) WakeUp(position);
            }
            return angry >= 0;
        }

        /// Hành tinh chắn đường bị đâm thì tỉnh dậy cáu kỉnh.
        void WakeUp(Vector2 position)
        {
            for (int i = 0; i < planets.Length; i++)
            {
                if (i == level.StartIndex || i == level.TargetIndex) continue;
                if (Vector2.Distance(position, level.Planets[i].Position) > level.Planets[i].Radius + 0.5f) continue;
                angry = i;
                planets[i].sprite = Load(theme.Planets[i] + "_angry");
            }
        }

        void Calm()
        {
            if (angry < 0) return;
            planets[angry].sprite = Load(theme.Planets[angry]);
            angry = -1;
        }

        public void ShowAim(List<Vector3> path)
        {
            const int Spacing = 5;
            int count = path == null ? 0 : path.Count / Spacing;
            while (aimDots.Count < count) aimDots.Add(Add("AimDot", "dot", Vector2.zero, 1f, 4));
            for (int i = 0; i < aimDots.Count; i++)
            {
                // bỏ vài chấm đầu nằm khuất sau xe
                aimDots[i].enabled = i < count && Vector2.Distance(path[i * Spacing + Spacing - 1], path[0]) > 1.6f;
                if (!aimDots[i].enabled) continue;
                float t = (float)i / count;
                aimDots[i].transform.localPosition = path[i * Spacing + Spacing - 1];
                aimDots[i].transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 0.75f, t);
                aimDots[i].color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.7f, t));
            }
        }

        void Settle()
        {
            settleFrom = rider.localPosition;
            settle = 0f;
        }

        void LateUpdate()
        {
            float time = Time.time;
            MoveBackdrop(time);
            MoveRider(time);
            MovePuffs();
        }

        void MoveBackdrop(float time)
        {
            cloudsMid.localPosition = new Vector3(Mathf.Sin(time * 0.11f) * 0.5f, -5f + Mathf.Sin(time * 0.3f) * 0.05f);
            cloudsFront.localPosition = new Vector3(Mathf.Sin(time * 0.16f + 1f) * -0.7f, -5.7f + Mathf.Sin(time * 0.4f) * 0.07f);
            foreach (Lantern lantern in lanterns)
            {
                float y = Mathf.Repeat(time * lantern.Speed + lantern.Phase, 13f) - 6.5f;
                lantern.Transform.localPosition = new Vector3(lantern.X + Mathf.Sin(time * 0.5f + lantern.Phase) * 0.35f, y);
                lantern.Transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 0.8f + lantern.Phase) * 7f);
            }

            // Hành tinh ngủ thì đung đưa thở nhẹ, cáu thì rung bần bật.
            for (int i = 0; i < planets.Length; i++)
            {
                if (i == level.StartIndex || i == level.TargetIndex) continue;
                float sway = i == angry ? Mathf.Sin(time * 40f) * 2.5f : Mathf.Sin(time * 0.9f + i) * 2f;
                planets[i].transform.localRotation = Quaternion.Euler(0f, 0f, sway);
                planets[i].transform.localScale = Vector3.one * (PlanetScale(i) * (1f + Mathf.Sin(time * 1.6f + i) * 0.008f));
            }

            // Người nhận nhún nhảy chờ thư, giao được thì nhảy cao hơn.
            Planet target = level.Planets[level.TargetIndex];
            bool cheering = ride == Ride.Landed;
            Vector2 up = Quaternion.Euler(0f, 0f, theme.RecipientAngle) * Vector2.up;
            float hop = Mathf.Abs(Mathf.Sin(time * (cheering ? 8f : 3f))) * (cheering ? 0.22f : 0.06f);
            recipient.localPosition = target.Position + up * (target.Radius + hop);
            recipient.localRotation = Quaternion.Euler(0f, 0f, theme.RecipientAngle + Mathf.Sin(time * 3f) * 3f);
            pin.localPosition = target.Position + new Vector2(-0.12f, target.Radius + 1.75f + Mathf.Sin(time * 3.5f) * 0.12f);
            pin.localScale = Vector3.one * (cheering ? 0f : 0.8f);
        }

        void MoveRider(float time)
        {
            settle = Mathf.MoveTowards(settle, 1f, Time.deltaTime / SettleTime);
            bool onGround = ride == Ride.Parked || ride == Ride.Landed;
            float radius = level.Planets[ride == Ride.Landed ? level.TargetIndex : level.StartIndex].Radius;
            Vector2 goal = onGround ? center + surfaceUp * (radius + (ride == Ride.Parked ? TailLength : WheelHeight)) : center;
            float hop = ride == Ride.Landed ? Mathf.Abs(Mathf.Sin((time - landedAt) * 7f)) * 0.14f
                : ride == Ride.Parked ? Mathf.Sin(time * 22f) * 0.006f : 0f;
            if (onGround) goal += surfaceUp * hop;
            rider.localPosition = Vector2.Lerp(settleFrom, goal, settle);

            // Xe chạy sang trái thì lật gương để người lái không lộn đầu.
            Vector2 forward = ride == Ride.Landed ? new Vector2(surfaceUp.y, -surfaceUp.x) : heading;
            bool mirrored = ride != Ride.Landed && forward.x < 0f;
            float angle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            if (ride == Ride.Crashed || ride == Ride.Drifting) angle += Mathf.Sin((time - landedAt) * 9f) * 14f;
            var rotation = Quaternion.Euler(0f, 0f, angle);
            rider.localRotation = settle < 1f ? Quaternion.Slerp(rider.localRotation, rotation, settle) : rotation;
            rider.localScale = new Vector3(RiderScale, mirrored ? -RiderScale : RiderScale, 1f);

            flame.enabled = ride == Ride.Flying;
            float flicker = 0.85f + Mathf.Sin(time * 45f) * 0.12f;
            flame.transform.localScale = new Vector3(flicker * (boosting ? 1.5f : 0.95f), boosting ? 1.25f : 0.9f, 1f);
            // khung ngọn lửa bám vào miệng ống xả khi dài ra
            flame.transform.localPosition = new Vector3(-0.88f - 0.42f * flame.transform.localScale.x, -0.29f, 0f);
        }

        void MovePuffs()
        {
            if (ride == Ride.Flying && (nextPuff -= Time.deltaTime) <= 0f)
            {
                nextPuff = boosting ? 0.045f : 0.08f;
                var renderer = Add("Puff", "puff", flame.transform.position - transform.position, 0.2f, 3);
                puffs.Add(new Puff { Renderer = renderer, Velocity = -heading * 0.6f + Random.insideUnitCircle * 0.25f });
            }
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                Puff puff = puffs[i];
                puff.Age += Time.deltaTime / 1.1f;
                if (puff.Age >= 1f)
                {
                    Destroy(puff.Renderer.gameObject);
                    puffs.RemoveAt(i);
                    continue;
                }
                puff.Renderer.transform.localPosition += (Vector3)(puff.Velocity * Time.deltaTime);
                puff.Renderer.transform.localScale = Vector3.one * Mathf.Lerp(0.25f, 0.62f, Mathf.Sqrt(puff.Age));
                puff.Renderer.color = new Color(1f, 1f, 1f, 1f - puff.Age * puff.Age);
            }
        }

        SpriteRenderer Add(string objectName, string sprite, Vector2 at, float size, int order)
        {
            var renderer = new GameObject(objectName).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.transform.localPosition = at;
            renderer.transform.localScale = Vector3.one * size;
            renderer.sprite = sprite == "puff" ? puffSprite : Load(sprite);
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}

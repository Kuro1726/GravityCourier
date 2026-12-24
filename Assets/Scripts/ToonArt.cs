using UnityEngine;

namespace GravityCourier
{
    /// Hình kiểu hoạt hình phẳng viền đậm cho màn 1. Đơn vị vẽ là đơn vị thế giới, gốc ở giữa.
    public static class ToonArt
    {
        public static readonly Color Ink = Hex("2b1b3f");
        public static readonly Color Sky = Hex("2d2a6e");
        const float Line = 0.055f;

        public enum Mood { Normal, Happy, Scared }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }

        // ---------- hành tinh ----------

        /// Sprite rộng 4 đơn vị, hành tinh bán kính 1.
        public static Sprite HomePlanet()
        {
            var c = new Canvas(4f);
            Tree(c, 72f, 1f);
            Tree(c, 178f, 0.85f);
            Tree(c, 285f, 0.9f);
            Globe(c, Hex("63c96b"), Hex("3f9f5c"), Hex("a5e67a"));
            House(c, 125f, Hex("fff1d6"), Hex("e8503f"), true);
            return c.ToSprite();
        }

        public static Sprite TargetPlanet()
        {
            var c = new Canvas(4f);
            Tree(c, 45f, 0.9f);
            Tree(c, 300f, 1f);
            Globe(c, Hex("4fb4ee"), Hex("3183c9"), Hex("8fe07a"));
            House(c, 100f, Hex("ffe3a3"), Hex("8a5cd6"), false);
            Mailbox(c, 150f);
            Tree(c, 205f, 0.8f);
            return c.ToSprite();
        }

        static void Globe(Canvas c, Color sea, Color shade, Color land)
        {
            c.Circle(Vector2.zero, 1f, sea);
            var clip = new Vector3(0f, 0f, 1f - Line * 0.6f);
            // các mảng đất
            c.Flat(Canvas.CircleShape(new Vector2(-0.45f, 0.4f), 0.34f), land, clip);
            c.Flat(Canvas.CircleShape(new Vector2(-0.12f, 0.5f), 0.25f), land, clip);
            c.Flat(Canvas.CircleShape(new Vector2(0.55f, -0.15f), 0.3f), land, clip);
            c.Flat(Canvas.CircleShape(new Vector2(0.75f, -0.4f), 0.25f), land, clip);
            c.Flat(Canvas.CircleShape(new Vector2(-0.5f, -0.55f), 0.22f), land, clip);
            // bóng đổ hình lưỡi liềm ở góc dưới phải
            var lit = Canvas.CircleShape(new Vector2(-0.22f, 0.26f), 1.08f);
            var dark = shade;
            dark.a = 0.6f;
            c.Flat(p => -lit(p), dark, clip);
            // vệt sáng
            c.Flat(Canvas.CapsuleShape(new Vector2(-0.72f, 0.3f), new Vector2(-0.52f, 0.62f), 0.055f), new Color(1f, 1f, 1f, 0.75f), clip);
            c.Flat(Canvas.CircleShape(new Vector2(-0.34f, 0.74f), 0.05f), new Color(1f, 1f, 1f, 0.75f), clip);
        }

        // Đặt vật thể đứng trên bề mặt tại góc cho trước (độ, 90 = đỉnh).
        static System.Func<float, float, Vector2> Surface(float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            var up = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var right = new Vector2(up.y, -up.x);
            return (x, y) => right * x + up * (0.96f + y);
        }

        static void House(Canvas c, float degrees, Color wall, Color roof, bool postOffice)
        {
            var surface = Surface(degrees);
            System.Func<float, float, Vector2> at = (x, y) => surface(x * 1.25f, y * 1.2f);
            c.Polygon(wall, at(-0.3f, 0f), at(0.3f, 0f), at(0.3f, 0.4f), at(-0.3f, 0.4f));
            c.Polygon(roof, at(-0.42f, 0.36f), at(0.42f, 0.36f), at(0f, 0.74f));
            c.Polygon(Hex("8a4b32"), at(-0.2f, 0f), at(-0.04f, 0f), at(-0.04f, 0.23f), at(-0.2f, 0.23f));
            c.Polygon(Hex("ffd84d"), at(0.06f, 0.12f), at(0.22f, 0.12f), at(0.22f, 0.27f), at(0.06f, 0.27f));
            if (postOffice) c.Circle(at(0f, 0.48f), 0.08f, Hex("fff1d6"));
        }

        // Bụi cây tròn mọc sát đất: viền cả cụm trước rồi mới tô, để không có nét cắt ngang.
        static void Tree(Canvas c, float degrees, float size)
        {
            var at = Surface(degrees);
            c.Capsule(at(0f, 0f), at(0f, 0.16f * size), 0.065f * size, Hex("8a4b32"));
            var puffs = new[]
            {
                (at(-0.13f * size, 0.22f * size), 0.14f * size),
                (at(0.13f * size, 0.22f * size), 0.14f * size),
                (at(0f, 0.34f * size), 0.19f * size),
            };
            foreach (var (center, radius) in puffs) c.Flat(Canvas.CircleShape(center, radius + Line * 0.6f), Ink);
            foreach (var (center, radius) in puffs) c.Flat(Canvas.CircleShape(center, radius), Hex("2f9e6a"));
            c.Flat(Canvas.CircleShape(at(-0.06f * size, 0.4f * size), 0.075f * size), Hex("6fd07f"));
        }

        static void Mailbox(Canvas c, float degrees)
        {
            var at = Surface(degrees);
            c.Capsule(at(0f, 0f), at(0f, 0.25f), 0.035f, Hex("8a4b32"));
            c.Capsule(at(-0.08f, 0.33f), at(0.1f, 0.33f), 0.12f, Hex("e8503f"));
            c.Polygon(Hex("ffd84d"), at(0.08f, 0.4f), at(0.11f, 0.4f), at(0.11f, 0.6f), at(0.08f, 0.6f));
            c.Polygon(Hex("ffd84d"), at(0.1f, 0.6f), at(0.24f, 0.55f), at(0.1f, 0.5f));
        }

        // ---------- bưu tá ----------

        /// Sprite rộng 1.3 đơn vị: phi hành gia đội mũ bưu tá.
        public static Sprite Courier(Mood mood)
        {
            var c = new Canvas(1.3f, 256);
            Color suit = Hex("fff4e0"), red = Hex("e8503f"), cap = Hex("3b6fe0");
            // bình phản lực, chân, thân
            c.Box(new Vector2(-0.24f, -0.2f), new Vector2(0.1f, 0.17f), 0.06f, Hex("9aa7c7"));
            c.Capsule(new Vector2(-0.09f, -0.36f), new Vector2(-0.11f, -0.47f), 0.075f, red);
            c.Capsule(new Vector2(0.11f, -0.36f), new Vector2(0.13f, -0.47f), 0.075f, red);
            c.Box(new Vector2(0f, -0.21f), new Vector2(0.21f, 0.18f), 0.14f, suit);
            // túi thư đeo chéo
            c.Capsule(new Vector2(-0.16f, -0.05f), new Vector2(0.14f, -0.27f), 0.025f, Hex("8a4b32"));
            c.Box(new Vector2(0.18f, -0.27f), new Vector2(0.12f, 0.1f), 0.04f, Hex("c98a45"));
            c.Flat(Canvas.BoxShape(new Vector2(0.18f, -0.26f), new Vector2(0.06f, 0.038f), 0.008f), suit);
            // đầu
            c.Circle(new Vector2(0f, 0.15f), 0.31f, suit);
            c.Circle(new Vector2(0.015f, 0.12f), 0.235f, Hex("ffcfa8"));
            // mũ
            c.Box(new Vector2(0f, 0.385f), new Vector2(0.24f, 0.085f), 0.08f, cap);
            c.Capsule(new Vector2(0.04f, 0.31f), new Vector2(0.3f, 0.31f), 0.04f, cap);
            c.Circle(new Vector2(0f, 0.41f), 0.042f, Hex("ffd84d"));
            // mặt
            Vector2 left = new Vector2(-0.075f, 0.14f), right = new Vector2(0.11f, 0.14f);
            foreach (Vector2 eye in new[] { left, right })
            {
                if (mood == Mood.Happy)
                {
                    c.Flat(Canvas.CapsuleShape(eye + new Vector2(-0.045f, -0.01f), eye + new Vector2(0f, 0.03f), 0.018f), Ink);
                    c.Flat(Canvas.CapsuleShape(eye + new Vector2(0f, 0.03f), eye + new Vector2(0.045f, -0.01f), 0.018f), Ink);
                }
                else
                {
                    float radius = mood == Mood.Scared ? 0.062f : 0.045f;
                    if (mood == Mood.Scared) c.Circle(eye, radius, Color.white, 0.022f);
                    c.Flat(Canvas.CircleShape(eye, mood == Mood.Scared ? 0.022f : radius), Ink);
                    if (mood == Mood.Normal) c.Flat(Canvas.CircleShape(eye + new Vector2(0.015f, 0.016f), 0.016f), Color.white);
                }
            }
            var blush = new Color(0.95f, 0.45f, 0.45f, 0.6f);
            c.Flat(Canvas.CircleShape(new Vector2(-0.14f, 0.06f), 0.036f), blush);
            c.Flat(Canvas.CircleShape(new Vector2(0.175f, 0.06f), 0.036f), blush);
            if (mood == Mood.Scared) c.Flat(Canvas.CircleShape(new Vector2(0.02f, 0.02f), 0.045f), Ink);
            else if (mood == Mood.Happy) c.Flat(Canvas.BoxShape(new Vector2(0.02f, 0.035f), new Vector2(0.055f, 0.035f), 0.035f), Ink);
            else c.Flat(Canvas.CapsuleShape(new Vector2(-0.015f, 0.035f), new Vector2(0.05f, 0.035f), 0.016f), Ink);
            return c.ToSprite();
        }

        public static Sprite Flame()
        {
            var c = new Canvas(1f, 128);
            c.Polygon(Hex("ff8a2b"), new Vector2(-0.2f, 0.2f), new Vector2(0.2f, 0.2f), new Vector2(0f, -0.42f));
            c.Flat(Canvas.PolygonShape(new Vector2(-0.1f, 0.17f), new Vector2(0.1f, 0.17f), new Vector2(0f, -0.18f)), Hex("ffe45c"));
            return c.ToSprite();
        }

        // ---------- đồ vật và nền ----------

        public static Sprite Parcel()
        {
            var c = new Canvas(1.2f, 128);
            c.Box(Vector2.zero, new Vector2(0.4f, 0.34f), 0.07f, Hex("e0a15a"), 0.09f);
            c.Flat(Canvas.BoxShape(new Vector2(0f, -0.22f), new Vector2(0.39f, 0.11f), 0.05f), Hex("c07e3f"));
            c.Flat(Canvas.BoxShape(Vector2.zero, new Vector2(0.065f, 0.34f), 0f), Hex("e8503f"));
            c.Flat(Canvas.BoxShape(new Vector2(0f, 0.05f), new Vector2(0.4f, 0.06f), 0f), Hex("e8503f"));
            c.Circle(new Vector2(-0.13f, 0.41f), 0.11f, Hex("e8503f"), 0.07f);
            c.Circle(new Vector2(0.13f, 0.41f), 0.11f, Hex("e8503f"), 0.07f);
            c.Circle(new Vector2(0f, 0.37f), 0.07f, Hex("e8503f"), 0.07f);
            return c.ToSprite();
        }

        /// Ngôi sao lấp lánh 4 cánh, rộng 1 đơn vị.
        public static Sprite Sparkle()
        {
            var c = new Canvas(1f, 64);
            c.Flat(Canvas.PolygonShape(
                new Vector2(0f, 0.5f), new Vector2(0.11f, 0.11f), new Vector2(0.5f, 0f), new Vector2(0.11f, -0.11f),
                new Vector2(0f, -0.5f), new Vector2(-0.11f, -0.11f), new Vector2(-0.5f, 0f), new Vector2(-0.11f, 0.11f)), Color.white);
            return c.ToSprite();
        }

        /// Hành tinh nhỏ ở xa, rộng 4 đơn vị.
        public static Sprite FarPlanet(Color color, bool ringed)
        {
            var c = new Canvas(4f, 256);
            var ring = new Color(1f, 0.83f, 0.5f);
            if (ringed) c.Capsule(new Vector2(-1.55f, -0.45f), new Vector2(1.55f, 0.45f), 0.14f, ring);
            c.Circle(Vector2.zero, 1f, color);
            var clip = new Vector3(0f, 0f, 0.96f);
            c.Flat(Canvas.CircleShape(new Vector2(-0.35f, 0.3f), 0.24f), color * 0.85f + Color.black * 0.15f, clip);
            c.Flat(Canvas.CircleShape(new Vector2(0.4f, -0.2f), 0.17f), color * 0.85f + Color.black * 0.15f, clip);
            c.Flat(Canvas.CircleShape(new Vector2(-0.15f, -0.5f), 0.12f), color * 0.85f + Color.black * 0.15f, clip);
            if (ringed) c.Capsule(new Vector2(-1.45f, -0.55f), new Vector2(0.2f, -0.1f), 0.08f, ring);
            return c.ToSprite();
        }

        // ---------- bộ vẽ ----------

        /// Vẽ hình theo khoảng cách có dấu (âm là bên trong) nên mép luôn nét.
        class Canvas
        {
            readonly float units, pixel;
            readonly int size;
            readonly Color[] colors;

            public Canvas(float units, int size = 512)
            {
                this.units = units;
                this.size = size;
                pixel = units / size;
                colors = new Color[size * size];
            }

            public static System.Func<Vector2, float> CircleShape(Vector2 at, float radius) => p => (p - at).magnitude - radius;

            public static System.Func<Vector2, float> CapsuleShape(Vector2 a, Vector2 b, float radius) => p =>
            {
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                return (p - a - ab * t).magnitude - radius;
            };

            public static System.Func<Vector2, float> BoxShape(Vector2 at, Vector2 half, float corner) => p =>
            {
                var q = new Vector2(Mathf.Abs(p.x - at.x), Mathf.Abs(p.y - at.y)) - half + Vector2.one * corner;
                return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - corner;
            };

            public static System.Func<Vector2, float> PolygonShape(params Vector2[] points) => p =>
            {
                float best = float.MaxValue;
                bool inside = false;
                for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                {
                    Vector2 a = points[i], b = points[j], ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, (p - a - ab * t).sqrMagnitude);
                    if (a.y > p.y != b.y > p.y && p.x < a.x + (p.y - a.y) / ab.y * ab.x) inside = !inside;
                }
                return inside ? -Mathf.Sqrt(best) : Mathf.Sqrt(best);
            };

            /// Tô màu không viền. clip = (x, y, bán kính) để cắt trong một hình tròn.
            public void Flat(System.Func<Vector2, float> shape, Color color, Vector3? clip = null)
            {
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) * pixel - units / 2f, (y + 0.5f) * pixel - units / 2f);
                    float distance = shape(p);
                    if (clip.HasValue) distance = Mathf.Max(distance, (p - (Vector2)clip.Value).magnitude - clip.Value.z);
                    float alpha = Mathf.Clamp01(0.5f - distance / pixel) * color.a;
                    if (alpha <= 0f) continue;
                    Color under = colors[y * size + x];
                    float total = alpha + under.a * (1f - alpha);
                    Color mixed = (color * alpha + under * (under.a * (1f - alpha))) / total;
                    mixed.a = total;
                    colors[y * size + x] = mixed;
                }
            }

            void Outlined(System.Func<Vector2, float> shape, Color color, float line)
            {
                Flat(p => shape(p) - line, Ink);
                Flat(shape, color);
            }

            public void Circle(Vector2 at, float radius, Color color, float line = Line) => Outlined(CircleShape(at, radius - line), color, line);
            public void Capsule(Vector2 a, Vector2 b, float radius, Color color, float line = Line) => Outlined(CapsuleShape(a, b, radius), color, line * 0.7f);
            public void Box(Vector2 at, Vector2 half, float corner, Color color, float line = Line * 0.6f) => Outlined(BoxShape(at, half, corner), color, line);
            public void Polygon(Color color, params Vector2[] points) => Outlined(PolygonShape(points), color, Line * 0.6f);

            public Sprite ToSprite()
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
                texture.SetPixels(colors);
                texture.Apply();
                return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / units);
            }
        }
    }
}

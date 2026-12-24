using System;
using UnityEngine;

namespace GravityCourier
{
    /// Mọi hình trong game được vẽ bằng code. Sprite nào cũng rộng đúng 1 đơn vị, scale để đổi cỡ.
    public static class Art
    {
        static readonly Vector3 Light = new Vector3(-0.5f, 0.6f, 0.62f).normalized;

        /// Quả cầu có bóng đổ và vân bề mặt.
        public static Sprite Planet(Color color, int seed)
        {
            return Draw(256, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y);
                float alpha = Mathf.Clamp01((1f - d) * 128f);
                if (alpha <= 0f) return Color.clear;

                float z = Mathf.Sqrt(Mathf.Max(0f, 1f - d * d));
                float u = x / (z + 0.7f), v = y / (z + 0.7f);
                float noise = Mathf.PerlinNoise(u * 2.2f + seed * 7.3f, v * 4f + seed * 3.1f) * 0.7f
                    + Mathf.PerlinNoise(u * 7f + seed, v * 7f + seed) * 0.3f;
                Color surface = color * Mathf.Lerp(0.65f, 1.3f, Mathf.SmoothStep(0f, 1f, noise));
                float lit = Mathf.Max(0f, Vector3.Dot(new Vector3(x, y, z), Light));
                Color result = surface * (0.28f + 0.9f * lit);
                result += color * (Mathf.Pow(1f - z, 3f) * 0.6f); // viền khí quyển
                result.a = alpha;
                return result;
            });
        }

        /// Quầng sáng mờ dần từ tâm ra.
        public static Sprite Glow()
        {
            return Draw(128, (x, y) =>
            {
                float fade = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                return new Color(1f, 1f, 1f, fade * fade);
            });
        }

        /// Vòng đứt nét đánh dấu điểm giao.
        public static Sprite Ring()
        {
            return Draw(256, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y);
                float band = Mathf.Clamp01((0.06f - Mathf.Abs(d - 0.92f)) * 128f);
                float dash = Mathf.Repeat(Mathf.Atan2(y, x) * 12f / (Mathf.PI * 2f), 1f) < 0.65f ? 1f : 0f;
                return new Color(1f, 1f, 1f, band * dash);
            });
        }

        /// Hộp bưu kiện buộc dây.
        public static Sprite Package()
        {
            return Draw(64, (x, y) =>
            {
                float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                if (edge > 0.95f) return Color.clear;
                if (edge > 0.82f) return new Color(0.45f, 0.27f, 0.13f);
                if (Mathf.Abs(x) < 0.14f || Mathf.Abs(y) < 0.14f) return new Color(1f, 0.85f, 0.35f);
                return y > 0f ? new Color(0.86f, 0.62f, 0.36f) : new Color(0.74f, 0.5f, 0.28f);
            });
        }

        /// Tàu bưu tá, mũi hướng lên.
        public static Sprite Rocket()
        {
            return Draw(128, (x, y) =>
            {
                // thân hình viên nang
                float halfWidth = y > 0.3f ? 0.38f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((y - 0.3f) / 0.68f, 2f))) : 0.38f;
                if (x * x + (y - 0.18f) * (y - 0.18f) < 0.2f * 0.2f)
                    return x < -0.04f && y > 0.2f ? new Color(0.8f, 0.95f, 1f) : new Color(0.2f, 0.55f, 0.85f);
                if (y > -0.5f && Mathf.Abs(x) <= halfWidth)
                {
                    Color body = y > 0.62f ? new Color(0.95f, 0.35f, 0.25f) : new Color(0.93f, 0.94f, 0.97f);
                    return x > 0.15f ? body * new Color(0.78f, 0.8f, 0.86f) : body;
                }
                // cánh đuôi
                if (y < -0.1f && y > -0.85f && Mathf.Abs(x) < 0.38f + (-0.1f - y) * 0.6f && Mathf.Abs(x) > 0.2f)
                    return new Color(0.95f, 0.35f, 0.25f);
                return Color.clear;
            });
        }

        /// Ngôi sao 5 cánh.
        public static Sprite Star()
        {
            return Draw(128, (x, y) =>
            {
                const float Sector = Mathf.PI * 2f / 5f;
                float angle = Mathf.Repeat(Mathf.Atan2(x, y), Sector);
                if (angle > Sector / 2f) angle = Sector - angle;
                // cạnh sao nối đỉnh ngoài (góc 0) với đỉnh trong (nửa cung)
                var p = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Sqrt(x * x + y * y);
                var tip = new Vector2(0.98f, 0f);
                var notch = new Vector2(Mathf.Cos(Sector / 2f), Mathf.Sin(Sector / 2f)) * 0.45f;
                Vector2 edge = notch - tip, offset = p - tip;
                return edge.x * offset.y - edge.y * offset.x >= 0f ? Color.white : Color.clear;
            });
        }

        /// vẽ theo toạ độ -1..1, khử răng cưa bằng cách lấy 4 mẫu mỗi điểm ảnh.
        static Sprite Draw(int size, Func<float, float, Color> pixel)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector3 sum = Vector3.zero;
                float alpha = 0f;
                for (int s = 0; s < 4; s++)
                {
                    float px = (x + 0.25f + 0.5f * (s % 2)) / size * 2f - 1f;
                    float py = (y + 0.25f + 0.5f * (s / 2)) / size * 2f - 1f;
                    Color c = pixel(px, py);
                    sum += new Vector3(c.r, c.g, c.b) * c.a;
                    alpha += c.a;
                }
                if (alpha > 0f) sum /= alpha;
                colors[y * size + x] = new Color(sum.x, sum.y, sum.z, alpha / 4f);
            }
            texture.SetPixels(colors);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}

using UnityEngine;

namespace GravityCourier
{
    public sealed class Level
    {
        public readonly string Name;
        public readonly Planet[] Planets;
        public readonly int StartIndex = 0;
        public readonly int TargetIndex = 1;
        public Vector2[] Packages { get; private set; } = new Vector2[0];

        Level(string name, params Planet[] planets)
        {
            Name = name;
            Planets = planets;
        }

        Level With(params Vector2[] packages)
        {
            Packages = packages;
            return this;
        }

        // Quy ước: hành tinh đầu là điểm xuất phát, hành tinh thứ hai là nơi nhận hàng.
        public static readonly Level[] All =
        {
            new Level("Đơn đầu tiên",
                new Planet(-6.2f, -1.7f, 1.6f, 14f),
                new Planet(5.9f, 1f, 1.4f, 10f))
                .With(new Vector2(-1.45f, -0.52f), new Vector2(0.23f, -0.11f), new Vector2(1.90f, 0.29f)),
            new Level("Người khổng lồ chắn đường",
                new Planet(-7.5f, 0f, 0.9f, 6f),
                new Planet(7.5f, 0f, 0.8f, 6f),
                new Planet(0f, 0f, 1.6f, 28f))
                .With(new Vector2(-3.91f, 3.88f), new Vector2(-0.06f, 4.98f), new Vector2(3.79f, 3.73f)),
            new Level("Khe hẹp",
                new Planet(-7.5f, -3f, 0.9f, 6f),
                new Planet(7f, 3f, 0.7f, 6f),
                new Planet(-1.5f, 1.8f, 1.2f, 18f),
                new Planet(2.5f, -2f, 1.3f, 20f))
                .With(new Vector2(-3.30f, -2.09f), new Vector2(0.88f, 0.73f), new Vector2(4.08f, 3.61f)),
        };
    }
}

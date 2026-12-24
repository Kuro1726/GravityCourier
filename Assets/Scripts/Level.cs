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
                new Planet(-7f, -0.6f, 1.35f, 10f),
                new Planet(7f, -0.4f, 1.2f, 9f),
                new Planet(0f, -1.1f, 2.1f, 30f))
                .With(new Vector2(-2.6f, 1.4f), new Vector2(0.18f, 1.85f), new Vector2(2.83f, 1.42f)),
            new Level("Khe hẹp",
                new Planet(-7f, -1.9f, 1.35f, 10f),
                new Planet(7f, 1.2f, 1.15f, 9f),
                new Planet(-1.9f, 2f, 1.4f, 16f),
                new Planet(2.4f, -2.2f, 1.5f, 18f))
                .With(new Vector2(-2.71f, -1.75f), new Vector2(-0.3f, -0.59f), new Vector2(2.48f, 0.7f)),
        };
    }
}

namespace GravityCourier
{
    public sealed class Level
    {
        public readonly string Name;
        public readonly Planet[] Planets;
        public readonly int StartIndex = 0;
        public readonly int TargetIndex = 1;

        Level(string name, params Planet[] planets)
        {
            Name = name;
            Planets = planets;
        }

        // Quy ước: hành tinh đầu là điểm xuất phát, hành tinh thứ hai là nơi nhận hàng.
        public static readonly Level[] All =
        {
            new Level("Đơn đầu tiên",
                new Planet(-7f, -2f, 1.0f, 8f),
                new Planet(6f, 2f, 0.9f, 8f)),
            new Level("Người khổng lồ chắn đường",
                new Planet(-7.5f, 0f, 0.9f, 6f),
                new Planet(7.5f, 0f, 0.8f, 6f),
                new Planet(0f, 0f, 1.6f, 28f)),
            new Level("Khe hẹp",
                new Planet(-7.5f, -3f, 0.9f, 6f),
                new Planet(7f, 3f, 0.7f, 6f),
                new Planet(-1.5f, 1.8f, 1.2f, 18f),
                new Planet(2.5f, -2f, 1.3f, 20f)),
        };
    }
}

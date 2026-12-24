using UnityEngine;

namespace GravityCourier
{
    public readonly struct Planet
    {
        public readonly Vector2 Position;
        public readonly float Radius;
        public readonly float Mass;

        public Planet(float x, float y, float radius, float mass)
        {
            Position = new Vector2(x, y);
            Radius = radius;
            Mass = mass;
        }
    }

    public enum FlightResult { Flying, Delivered, Crashed, Lost }

    /// Vật lý thuần, không phụ thuộc scene: game, đường ngắm và bộ kiểm tra màn dùng chung.
    public static class GravitySim
    {
        public const float Step = 0.02f;
        public const float CourierRadius = 0.18f;
        public const float BoundsX = 12f;
        public const float BoundsY = 7.5f;
        public const float MaxFlightTime = 20f;
        public const float MinLaunch = 2f;
        public const float MaxLaunch = 9f;
        public const float PackageRadius = 0.45f;

        /// Đánh dấu (theo bit) những bưu kiện mà bưu tá đang chạm vào.
        public static int Collect(Level level, Vector2 position, int collected)
        {
            float touch = PackageRadius + CourierRadius;
            for (int i = 0; i < level.Packages.Length; i++)
                if ((level.Packages[i] - position).sqrMagnitude <= touch * touch)
                    collected |= 1 << i;
            return collected;
        }

        public static int Count(int collected)
        {
            int count = 0;
            for (; collected != 0; collected >>= 1) count += collected & 1;
            return count;
        }

        public static FlightResult Advance(Level level, ref Vector2 position, ref Vector2 velocity, Vector2 thrust)
        {
            Vector2 acceleration = thrust;
            foreach (Planet planet in level.Planets)
            {
                Vector2 offset = planet.Position - position;
                float distance = offset.magnitude;
                acceleration += offset * (planet.Mass / (distance * distance * distance));
            }

            velocity += acceleration * Step;
            position += velocity * Step;

            for (int i = 0; i < level.Planets.Length; i++)
            {
                if (i == level.StartIndex && Vector2.Dot(velocity, position - level.Planets[i].Position) > 0f)
                    continue; // đang rời hành tinh xuất phát
                float touch = level.Planets[i].Radius + CourierRadius;
                if ((level.Planets[i].Position - position).sqrMagnitude <= touch * touch)
                    return i == level.TargetIndex ? FlightResult.Delivered : FlightResult.Crashed;
            }

            bool outside = Mathf.Abs(position.x) > BoundsX || Mathf.Abs(position.y) > BoundsY;
            return outside ? FlightResult.Lost : FlightResult.Flying;
        }

        public static Vector2 LaunchPosition(Level level, Vector2 direction)
        {
            Planet start = level.Planets[level.StartIndex];
            return start.Position + direction.normalized * (start.Radius + CourierRadius + 0.02f);
        }

        public static FlightResult Simulate(Level level, Vector2 launchVelocity, out int collected)
        {
            collected = 0;
            Vector2 position = LaunchPosition(level, launchVelocity);
            Vector2 velocity = launchVelocity;
            for (float time = 0f; time < MaxFlightTime; time += Step)
            {
                FlightResult result = Advance(level, ref position, ref velocity, Vector2.zero);
                collected = Collect(level, position, collected);
                if (result != FlightResult.Flying) return result;
            }
            return FlightResult.Lost;
        }
    }
}

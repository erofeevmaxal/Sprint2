using Sprint2.Affiliation;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Paint
{
    internal struct ProjectileShield
    {
        public Entity Robot;
        public AffiliationColor Color;
        public float2 Center;
        public float Radius;

        // Test the entering intersection only. Shots leaving a dome remain free to exit.
        public bool Intersect(float2 start, float2 direction, float distance, out float fraction, out float2 normal)
        {
            var offset = start - Center;
            float approach = -math.dot(offset, direction);
            float discriminant = approach * approach - math.lengthsq(offset) + Radius * Radius;
            fraction = 0;
            normal = default;
            if (approach <= 0 || discriminant <= 0) return false;

            float travel = approach - math.sqrt(discriminant);
            if (travel > distance) return false;
            fraction = math.max(0, travel) / distance;
            normal = math.normalizesafe(offset + direction * travel, -direction);
            return true;
        }
    }
}

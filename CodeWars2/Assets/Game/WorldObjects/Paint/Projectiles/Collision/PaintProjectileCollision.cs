using Sprint2.Arena;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Unity.Entities;
using Unity.Physics;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Paint
{
    internal struct PaintProjectileCollision : ICollector<RaycastHit>
    {
        public Entity Source;
        public BufferLookup<ArenaWallTriangle> Walls;
        public ComponentLookup<WorldObject> Objects;
        public ComponentLookup<RobotIdentity> Robots;
        public Entity Target;
        public float2 Normal;

        public bool EarlyOutOnFirstHit => false;
        public float MaxFraction { get; set; }
        public int NumHits { get; private set; }

        public bool AddHit(RaycastHit hit)
        {
            if (hit.Fraction > MaxFraction) return false;
            if (hit.Entity == Source && (Robots.HasComponent(hit.Entity) || hit.Fraction == 0)) return false;
            bool obstacle = Walls.HasBuffer(hit.Entity) || Robots.HasComponent(hit.Entity) ||
                (Objects.TryGetComponent(hit.Entity, out var item) && item.Type != WorldObjectType.Module);
            if (!obstacle) return false;

            Target = hit.Entity;
            Normal = math.normalizesafe(hit.SurfaceNormal.xy);
            MaxFraction = hit.Fraction;
            NumHits = 1;
            return true;
        }
    }
}

using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Robots;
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
        public ComponentLookup<ColorAffiliation> Affiliations;
        public AffiliationColor IgnoredRobotColor;
        public Entity Target;
        public float2 Normal;

        public bool EarlyOutOnFirstHit => false;
        public float MaxFraction { get; set; }
        public int NumHits { get; private set; }

        public bool Cast(ref CollisionWorld world, float2 start, float2 end)
        {
            MaxFraction = 1;
            NumHits = 0;
            return world.CastRay(new RaycastInput
            {
                Start = new float3(start, 0),
                End = new float3(end, 0),
                Filter = CollisionFilter.Default
            }, ref this);
        }

        public bool AddHit(RaycastHit hit)
        {
            if (hit.Fraction > MaxFraction) return false;
            bool robot = Robots.HasComponent(hit.Entity);
            if (hit.Entity == Source && (robot || hit.Fraction == 0)) return false;
            if (robot && IgnoredRobotColor != AffiliationColor.Neutral &&
                Affiliations.TryGetComponent(hit.Entity, out var affiliation) && affiliation.Color == IgnoredRobotColor)
                return false;

            bool obstacle = Walls.HasBuffer(hit.Entity) || robot ||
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

using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;

namespace Sprint2.WorldObjects.Cannon
{
    internal struct CannonObstacleQuery
    {
        public PhysicsWorldSingleton Physics;
        public BufferLookup<ArenaWallTriangle> Walls;
        public ComponentLookup<WorldObject> Objects;

        public bool Cast(Entity source, float2 start, float2 end, out float fraction)
        {
            var hit = new SolidHit
            {
                Source = source,
                Walls = Walls,
                Objects = Objects,
                MaxFraction = 1
            };
            bool blocked = Physics.CastRay(new RaycastInput
            {
                Start = new float3(start, 0),
                End = new float3(end, 0),
                Filter = CollisionFilter.Default
            }, ref hit);
            fraction = hit.MaxFraction;
            return blocked;
        }

        private struct SolidHit : ICollector<RaycastHit>
        {
            public Entity Source;
            public BufferLookup<ArenaWallTriangle> Walls;
            public ComponentLookup<WorldObject> Objects;

            public bool EarlyOutOnFirstHit => false;
            public float MaxFraction { get; set; }
            public int NumHits { get; private set; }

            public bool AddHit(RaycastHit hit)
            {
                if (hit.Entity == Source) return false;
                bool building = Objects.TryGetComponent(hit.Entity, out var item) && ArenaPlacement.IsBuilding(item.Type);
                if (!building && !Walls.HasBuffer(hit.Entity)) return false;

                MaxFraction = hit.Fraction;
                NumHits = 1;
                return true;
            }
        }
    }
}

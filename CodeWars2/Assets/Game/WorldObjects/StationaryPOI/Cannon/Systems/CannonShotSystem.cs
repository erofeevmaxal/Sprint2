using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.WorldObjects.Paint;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Cannon
{
    [DisableAutoCreation]
    public partial class CannonShotSystem : SystemBase
    {
        private EntityQuery shots;
        private Random random = new Random(0xb4103fa9);

        protected override void OnCreate()
        {
            shots = GetEntityQuery(typeof(CannonShot));
            RequireForUpdate(shots);
            RequireForUpdate<MatchState>();
            RequireForUpdate<PhysicsWorldSingleton>();
        }

        protected override void OnUpdate()
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            if (match.Finished)
            {
                EntityManager.DestroyEntity(shots);
                return;
            }
            if (!match.Running) return;

            EntityManager.CompleteDependencyBeforeRO<PhysicsWorldSingleton>();
            var obstacles = new CannonObstacleQuery
            {
                Physics = SystemAPI.GetSingleton<PhysicsWorldSingleton>(),
                Walls = SystemAPI.GetBufferLookup<ArenaWallTriangle>(true),
                Objects = SystemAPI.GetComponentLookup<WorldObject>(true)
            };
            var territory = new PaintTerritory(EntityManager);
            using var commands = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (shot, transform, entity) in
                     SystemAPI.Query<RefRO<CannonShot>, RefRW<LocalTransform>>().WithEntityAccess())
            {
                var bullet = shot.ValueRO;
                var start = transform.ValueRO.Position.xy;
                var end = start + bullet.Velocity * SystemAPI.Time.DeltaTime;
                bool solid = obstacles.Cast(bullet.Source, start, end, out float fraction);
                // Stay just in front of a solid surface when resolving the ground cell.
                var traceEnd = solid ? math.lerp(start, end, math.max(0, fraction - 0.001f)) : end;
                if (!CannonPaintTrace.Hit(territory, bullet, start, traceEnd, solid, out var paintCell, out var impact))
                {
                    transform.ValueRW.Position.xy = end;
                    continue;
                }

                if (paintCell.HasValue && territory.CanPaint(paintCell.Value, bullet.Color))
                {
                    territory.Apply(paintCell.Value, bullet.Color);
                    var cell = (float2)paintCell.Value;
                    SpawnSplash(commands, bullet, math.clamp(impact, cell + 0.13f, cell + 0.87f));
                }

                commands.DestroyEntity(entity);
            }
            commands.Playback(EntityManager);
        }

        private void SpawnSplash(EntityCommandBuffer commands, in CannonShot bullet, float2 impact)
        {
            var color = bullet.Color == TerritoryOwner.Blue ? AffiliationColor.Blue : AffiliationColor.Red;
            for (int i = 0; i < 9; i++)
            {
                float duration = random.NextFloat(0.18f, 0.36f);
                float size = random.NextFloat(0.07f, 0.16f);
                var velocity = random.NextFloat2Direction() * random.NextFloat(0.8f, 3);
                var particle = commands.Instantiate(bullet.PaintDrop);
                commands.SetComponent(particle, LocalTransform.FromPositionRotationScale(new float3(impact, -0.25f), quaternion.identity, size));
                commands.AddComponent(particle, new ColorAffiliation { Color = color });
                commands.AddComponent(particle, new CannonSplash
                {
                    Velocity = velocity,
                    Duration = duration,
                    TimeLeft = duration,
                    Size = size
                });
            }
        }
    }
}

using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Robots;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Paint
{
    [DisableAutoCreation]
    public partial class PaintProjectileSystem : SystemBase
    {
        private Random random = new Random(0xb4103fa9);

        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<PhysicsWorldSingleton>();
            RequireForUpdate<PaintProjectile>();
        }

        protected override void OnUpdate()
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            if (!match.Running && !match.Finished) return;
            EntityManager.CompleteDependencyBeforeRO<PhysicsWorldSingleton>();
            var physics = SystemAPI.GetSingleton<PhysicsWorldSingleton>();
            var walls = SystemAPI.GetBufferLookup<ArenaWallTriangle>(true);
            var objects = SystemAPI.GetComponentLookup<WorldObject>(true);
            var robots = SystemAPI.GetComponentLookup<RobotIdentity>(true);
            var territory = new PaintTerritory(EntityManager);
            using var commands = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (bullet, pose, affiliation, entity) in
                     SystemAPI.Query<RefRW<PaintProjectile>, RefRW<LocalTransform>, RefRO<ColorAffiliation>>().WithEntityAccess())
            {
                if (match.Finished)
                {
                    commands.DestroyEntity(entity);
                    continue;
                }

                float distance = math.min(bullet.ValueRO.Remaining, bullet.ValueRO.Speed * SystemAPI.Time.DeltaTime);
                var start = pose.ValueRO.Position.xy;
                var end = start + bullet.ValueRO.Direction * distance;
                var hit = new PaintProjectileCollision
                {
                    Source = bullet.ValueRO.Source,
                    Walls = walls,
                    Objects = objects,
                    Robots = robots,
                    MaxFraction = 1
                };
                bool solid = distance > 0 && physics.CastRay(new RaycastInput
                {
                    Start = new float3(start, 0),
                    End = new float3(end, 0),
                    Filter = CollisionFilter.Default
                }, ref hit);

                var color = affiliation.ValueRO.Color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                bool enemy = PaintProjectileTrace.HitEnemy(territory.Colors, color, start, end, out var cell, out float fraction)
                    && (!solid || fraction < hit.MaxFraction);
                float travel = enemy ? fraction : solid ? hit.MaxFraction : 1;
                var impact = math.lerp(start, end, travel);
                bullet.ValueRW.Remaining = math.max(0, bullet.ValueRO.Remaining - distance * travel);
                pose.ValueRW.Position.xy = impact;

                if (enemy)
                {
                    if (territory.CanPaint(cell, color))
                    {
                        territory.Apply(cell, color);
                        PaintProjectileSplash.Spawn(commands, bullet.ValueRO.SplashPrefab, impact,
                            affiliation.ValueRO.Color, ref random);
                    }
                }
                else if (solid && EntityManager.HasComponent<WallPaint>(hit.Target))
                {
                    var paint = EntityManager.GetComponentData<WallPaint>(hit.Target);
                    var owner = paint.Add(affiliation.ValueRO.Color, math.max(1, bullet.ValueRO.WallStrength));
                    EntityManager.SetComponentData(hit.Target, paint);
                    EntityManager.SetComponentData(hit.Target, new ColorAffiliation { Color = owner });
                    PaintProjectileSplash.Spawn(commands, bullet.ValueRO.SplashPrefab, impact,
                        affiliation.ValueRO.Color, ref random);
                }
                else if (!solid && bullet.ValueRO.Remaining <= 0)
                {
                    cell = CellCoordinates.FromPosition(impact);
                    if (territory.CanPaint(cell, color))
                    {
                        territory.Apply(cell, color);
                        PaintProjectileSplash.Spawn(commands, bullet.ValueRO.SplashPrefab, impact,
                            affiliation.ValueRO.Color, ref random);
                    }
                }

                bool bounce = !enemy && solid && walls.HasBuffer(hit.Target) &&
                    bullet.ValueRO.BouncesLeft > 0 && bullet.ValueRO.Remaining > 0 && math.lengthsq(hit.Normal) > 0;
                if (bounce)
                {
                    bullet.ValueRW.Direction = math.reflect(bullet.ValueRO.Direction, hit.Normal);
                    bullet.ValueRW.BouncesLeft--;
                    pose.ValueRW.Position.xy = impact + hit.Normal * 0.01f;
                }
                else if (enemy || solid || bullet.ValueRO.Remaining <= 0) commands.DestroyEntity(entity);
            }
            commands.Playback(EntityManager);
        }
    }
}

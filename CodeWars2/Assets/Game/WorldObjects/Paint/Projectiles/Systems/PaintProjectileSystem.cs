using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Robots;
using Sprint2.WorldObjects.Combat;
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
            var affiliations = SystemAPI.GetComponentLookup<ColorAffiliation>(true);
            var territory = new PaintTerritory(EntityManager);
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            float deltaTime = SystemAPI.Time.DeltaTime;

            foreach (var (bullet, pose, affiliation, entity) in
                     SystemAPI.Query<RefRW<PaintProjectile>, RefRW<LocalTransform>, RefRO<ColorAffiliation>>().WithEntityAccess())
            {
                if (match.Finished)
                {
                    commands.DestroyEntity(entity);
                    continue;
                }

                var shotColor = affiliation.ValueRO.Color;
                var color = shotColor == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                float remaining = match.ProjectileLifetimeSeconds > 0
                    ? math.max(0, match.ProjectileLifetimeSeconds - bullet.ValueRO.AgeSeconds)
                    : float.PositiveInfinity;
                float flightTime = math.min(deltaTime, remaining);
                bullet.ValueRW.AgeSeconds += flightTime;
                bool destroy = remaining <= deltaTime;
                float distance = bullet.ValueRO.Speed * flightTime;
                while (distance > 0)
                {
                    var start = pose.ValueRO.Position.xy;
                    var end = start + bullet.ValueRO.Direction * distance;
                    var hit = new PaintProjectileCollision
                    {
                        Source = bullet.ValueRO.Source,
                        Walls = walls,
                        Objects = objects,
                        Robots = robots,
                        Affiliations = affiliations,
                        IgnoredRobotColor = shotColor,
                        MaxFraction = 1
                    };
                    bool solid = physics.CastRay(new RaycastInput
                    {
                        Start = new float3(start, 0),
                        End = new float3(end, 0),
                        Filter = CollisionFilter.Default
                    }, ref hit);

                    bool ground = PaintProjectileTrace.HitEnemy(territory.Colors, color, start, end,
                        out var cell, out float fraction, true) && (!solid || fraction < hit.MaxFraction);
                    float travel = ground ? fraction : solid ? hit.MaxFraction : 1;
                    var impact = math.lerp(start, end, travel);
                    pose.ValueRW.Position.xy = impact;

                    if (solid && !ground)
                        PaintProjectileImpact.PushFigure(EntityManager, hit.Target, bullet.ValueRO.Direction, match.ProjectileFigureImpulse);

                    if (ground)
                    {
                        if (bullet.ValueRO.PaintRadius > 0 || territory.CanPaint(cell, color))
                        {
                            territory.PaintImpact(cell, bullet.ValueRO.PaintRadius, color);
                            PaintProjectileSplash.Spawn(commands, bullet.ValueRO.SplashPrefab, impact,
                                shotColor, ref random);
                        }
                    }
                    else if (solid && CombatHealth.Hit(EntityManager, hit.Target, shotColor,
                                 bullet.ValueRO.Direction, bullet.ValueRO.Damage > 0 ? bullet.ValueRO.Damage : 10,
                                 SystemAPI.Time.ElapsedTime))
                    {
                        PaintProjectileSplash.Spawn(commands, bullet.ValueRO.SplashPrefab, impact,
                            shotColor, ref random);
                    }
                    else if (solid && math.lengthsq(hit.Normal) > 0 &&
                             PaintProjectileImpact.Reflects(EntityManager, hit.Target, shotColor,
                                 walls.HasBuffer(hit.Target), bullet.ValueRO.PaintRadius))
                    {
                        bullet.ValueRW.Direction = math.reflect(bullet.ValueRO.Direction, hit.Normal);
                        // Clear the surface and use the rest of this tick after the reflection.
                        const float separation = 0.001f;
                        pose.ValueRW.Position.xy = impact + hit.Normal * separation;
                        distance = math.max(0, distance * (1 - travel) - separation);
                        continue;
                    }
                    else if (solid && PaintProjectileImpact.PaintFigure(EntityManager, hit.Target,
                                 shotColor, bullet.ValueRO.WallStrength))
                        PaintProjectileSplash.Spawn(commands, bullet.ValueRO.SplashPrefab, impact,
                            shotColor, ref random);

                    if (solid && !ground && bullet.ValueRO.PaintRadius > 0)
                        territory.PaintImpact(CellCoordinates.FromPosition(impact), bullet.ValueRO.PaintRadius, color);
                    destroy |= ground || solid;
                    break;
                }
                if (destroy) commands.DestroyEntity(entity);
            }
            commands.Playback(EntityManager);
        }
    }
}

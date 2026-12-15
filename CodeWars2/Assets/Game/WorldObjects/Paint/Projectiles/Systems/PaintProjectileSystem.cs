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
        private PaintTerritory territory;
        private EntityQuery cells;

        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<PhysicsWorldSingleton>();
            RequireForUpdate<PaintProjectile>();
            cells = GetEntityQuery(ComponentType.ReadOnly<ArenaCell>(), ComponentType.ReadOnly<CellOwner>());
            territory = new PaintTerritory(EntityManager);
        }

        protected override void OnUpdate()
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            if (!match.Running && !match.Finished) return;
            EntityManager.CompleteDependencyBeforeRO<PhysicsWorldSingleton>();
            var physics = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;
            var hit = new PaintProjectileCollision
            {
                Walls = SystemAPI.GetBufferLookup<ArenaWallTriangle>(true),
                Objects = SystemAPI.GetComponentLookup<WorldObject>(true),
                Robots = SystemAPI.GetComponentLookup<RobotIdentity>(true),
                Affiliations = SystemAPI.GetComponentLookup<ColorAffiliation>(true)
            };

            if (!match.Finished) territory.Refresh(cells);
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            float deltaTime = SystemAPI.Time.DeltaTime;
            bool trackEvents = SystemAPI.TryGetSingletonRW<ArenaEvents>(out var events);

            foreach (var (projectile, transform, affiliation, entity) in
                     SystemAPI.Query<RefRW<PaintProjectile>, RefRW<LocalTransform>, RefRO<ColorAffiliation>>().WithEntityAccess())
            {
                if (match.Finished)
                {
                    commands.DestroyEntity(entity);
                    continue;
                }

                ref var bullet = ref projectile.ValueRW;
                if (trackEvents && bullet.AgeSeconds == 0) events.ValueRW.Shots++;

                ref var pose = ref transform.ValueRW;
                var shotColor = affiliation.ValueRO.Color;
                hit.Source = bullet.Source;
                hit.IgnoredRobotColor = shotColor;
                var color = shotColor == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                float remaining = match.ProjectileLifetimeSeconds > 0
                    ? math.max(0, match.ProjectileLifetimeSeconds - bullet.AgeSeconds)
                    : float.PositiveInfinity;
                float flightTime = math.min(deltaTime, remaining);
                bullet.AgeSeconds += flightTime;
                bool destroy = remaining <= deltaTime;
                float distance = bullet.Speed * flightTime;
                while (distance > 0)
                {
                    var start = pose.Position.xy;
                    var end = start + bullet.Direction * distance;
                    bool solid = hit.Cast(ref physics, start, end);

                    bool ground = PaintProjectileTrace.HitEnemy(territory.Colors, color, start, end,
                        out var cell, out float fraction, true) && (!solid || fraction < hit.MaxFraction);
                    float travel = ground ? fraction : solid ? hit.MaxFraction : 1;
                    var impact = math.lerp(start, end, travel);
                    pose.Position.xy = impact;

                    if (solid && !ground)
                        PaintProjectileImpact.PushFigure(EntityManager, hit.Target, bullet.Direction, match.ProjectileFigureImpulse);

                    if (ground)
                    {
                        if (bullet.PaintRadius > 0 || territory.CanPaint(cell, color))
                        {
                            if (EntityManager.HasComponent<CourseWeaponTrial>(bullet.Source))
                                RecordPracticeImpact(bullet, cell, SystemAPI.Time.ElapsedTime - bullet.AgeSeconds);
                            territory.PaintImpact(cell, bullet.PaintRadius, color);
                            PaintProjectileSplash.Spawn(commands, bullet.SplashPrefab, impact,
                                shotColor, ref random);
                        }
                    }
                    else if (solid && CombatHealth.Hit(EntityManager, hit.Target, shotColor,
                                 bullet.Direction, bullet.Damage > 0 ? bullet.Damage : 10,
                                 SystemAPI.Time.ElapsedTime))
                    {
                        PaintProjectileSplash.Spawn(commands, bullet.SplashPrefab, impact,
                            shotColor, ref random);
                    }
                    else if (solid && math.lengthsq(hit.Normal) > 0 &&
                             PaintProjectileImpact.Reflects(EntityManager, hit.Target, shotColor,
                                 hit.Walls.HasBuffer(hit.Target), bullet.PaintRadius))
                    {
                        if (bullet.Bounces >= match.ProjectileMaxBounces)
                        {
                            destroy = true;
                            break;
                        }

                        bullet.Bounces++;
                        bullet.Direction = math.reflect(bullet.Direction, hit.Normal);
                        // Clear the surface and use the rest of this tick after the reflection.
                        const float separation = 0.001f;
                        pose.Position.xy = impact + hit.Normal * separation;
                        distance = math.max(0, distance * (1 - travel) - separation);
                        continue;
                    }
                    else if (solid && PaintProjectileImpact.PaintFigure(EntityManager, hit.Target,
                                 shotColor, bullet.WallStrength))
                        PaintProjectileSplash.Spawn(commands, bullet.SplashPrefab, impact,
                            shotColor, ref random);

                    if (solid && !ground && bullet.PaintRadius > 0)
                        territory.PaintImpact(CellCoordinates.FromPosition(impact), bullet.PaintRadius, color);
                    destroy |= ground || solid;
                    break;
                }
                if (destroy) commands.DestroyEntity(entity);
            }
            commands.Playback(EntityManager);
        }

        private void RecordPracticeImpact(in PaintProjectile bullet, int2 center, double firedAt)
        {
            var trial = EntityManager.GetComponentData<CourseWeaponTrial>(bullet.Source);
            // Pellets from the same shot have exactly the same spawn time, even if they land on different ticks.
            if (math.abs(trial.LastVolley - firedAt) > 0.002)
            {
                trial.LastVolley = firedAt;
                trial.Rows = 0;
            }
            int repainted = 0;
            for (int y = -bullet.PaintRadius; y <= bullet.PaintRadius; y++)
            for (int x = -bullet.PaintRadius; x <= bullet.PaintRadius; x++)
            {
                int2 cell = center + new int2(x, y);
                if (!territory.Colors.TryGetValue(cell, out var owner) || owner != TerritoryOwner.Red) continue;
                repainted++;
                // The exercise's firing lane spans the nine central rows.
                if (math.abs(cell.y) <= 4) trial.Rows |= 1 << (cell.y + 4);
            }
            if (repainted > trial.LargestSplash || math.countbits(trial.Rows) > trial.WidestVolley)
                trial.ImpactCell = center;
            trial.LargestSplash = math.max(trial.LargestSplash, repainted);
            trial.WidestVolley = math.max(trial.WidestVolley, math.countbits(trial.Rows));
            EntityManager.SetComponentData(bullet.Source, trial);
        }
    }
}

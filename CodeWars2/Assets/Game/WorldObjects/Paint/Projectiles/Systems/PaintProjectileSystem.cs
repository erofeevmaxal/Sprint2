using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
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

            using var shields = new NativeList<ProjectileShield>(Allocator.Temp);
            foreach (var (attack, team, body) in SystemAPI.Query<RefRO<RobotAttack>, RefRO<ColorAffiliation>,
                         RefRO<LocalTransform>>())
                if (attack.ValueRO.ShieldUntil > SystemAPI.Time.ElapsedTime)
                    shields.Add(new ProjectileShield
                    {
                        Color = team.ValueRO.Color, Center = body.ValueRO.Position.xy,
                        Radius = attack.ValueRO.ShieldRadius
                    });

            if (!match.Finished) territory.Refresh(cells);
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            float deltaTime = SystemAPI.Time.DeltaTime;
            bool trackEvents = SystemAPI.TryGetSingletonRW<ArenaEvents>(out var events);
            DynamicBuffer<PaintBurst> bursts = default;
            if (Multiplayer.LanSession.Active && Multiplayer.LanSession.Host)
                SystemAPI.TryGetSingletonBuffer<PaintBurst>(out bursts);
            double now = SystemAPI.Time.ElapsedTime;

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
                float remaining = match.ProjectileLifetimeSeconds > 0
                    ? math.max(0, match.ProjectileLifetimeSeconds - bullet.AgeSeconds)
                    : float.PositiveInfinity;
                float flightTime = math.min(deltaTime, remaining);
                bullet.AgeSeconds += flightTime;
                if (bullet.Healing > 0) pose.Rotation = quaternion.RotateZ(bullet.AgeSeconds * 6);
                bool destroy = remaining <= deltaTime;
                float distance = bullet.Speed * flightTime;
                while (distance > 0)
                {
                    var start = pose.Position.xy;
                    var end = start + bullet.Direction * distance;
                    hit.Source = bullet.Source;
                    hit.IgnoredRobotColor = bullet.Healing > 0 ? AffiliationColor.Neutral : shotColor;
                    var color = shotColor == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                    bool solid = hit.Cast(ref physics, start, end);

                    int shield = -1;
                    float travel = solid ? hit.MaxFraction : 1;
                    for (int i = 0; i < shields.Length; i++)
                    {
                        var dome = shields[i];
                        if (dome.Color == shotColor || !dome.Intersect(start, bullet.Direction, distance,
                            out float at, out var normal) || at > travel) continue;
                        shield = i;
                        hit.Normal = normal;
                        travel = at;
                    }

                    // Trace bodies from the centre, but let a shot clear its own footprint on hostile paint.
                    float skip = math.min(distance, bullet.MuzzleDistance);
                    bullet.MuzzleDistance -= skip;
                    int2 cell = default;
                    bool ground = false;
                    if (skip < distance && PaintProjectileTrace.HitEnemy(territory.Colors, color,
                        start + bullet.Direction * skip, end, out cell, out float fraction, true))
                    {
                        float at = (skip + (distance - skip) * fraction) / distance;
                        ground = at < travel || at == travel && !solid && shield < 0;
                        // A painted edge cell can protrude past the circular shield by half a diagonal.
                        if (ground)
                        {
                            foreach (var dome in shields)
                            {
                                if (dome.Color == shotColor || math.distancesq(dome.Center, CellCoordinates.Center(cell)) >
                                    dome.Radius * dome.Radius) continue;
                                ground = false;
                                break;
                            }
                        }
                        if (ground) travel = at;
                    }
                    var impact = math.lerp(start, end, travel);
                    pose.Position.xy = impact;

                    // The shield only redirects the shot. It still belongs to the original robot.
                    if (shield >= 0 && !ground) solid = false;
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
                                shotColor, ref random, bursts, now);
                        }
                    }
                    else if (solid && CombatHealth.Hit(EntityManager, hit.Target, shotColor,
                                 bullet.Direction, bullet.Damage > 0 ? bullet.Damage : 10,
                                 SystemAPI.Time.ElapsedTime, bullet.Healing))
                    {
                        PaintProjectileSplash.Spawn(commands, bullet.SplashPrefab, impact,
                            shotColor, ref random, bursts, now);
                    }
                    else if (shield >= 0 || solid && math.lengthsq(hit.Normal) > 0 &&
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
                            shotColor, ref random, bursts, now);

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

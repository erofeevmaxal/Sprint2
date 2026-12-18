using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Paint;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Combat
{
    [DisableAutoCreation]
    public partial class CombatHealthSystem : SystemBase
    {
        private PaintTerritory territory;
        private EntityQuery cells;

        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            cells = GetEntityQuery(ComponentType.ReadOnly<ArenaCell>(), ComponentType.ReadOnly<CellOwner>());
            territory = new PaintTerritory(EntityManager);
        }

        protected override void OnUpdate()
        {
            var match = SystemAPI.GetSingletonRW<MatchState>();
            if (!match.ValueRO.Running) return;

            bool training = SystemAPI.TryGetSingleton<TrainingArena>(out var arena);
            bool rescue = training && Training.TrainingSession.Stage == Training.TrainingStage.Rescue;
            float territoryDamage = match.ValueRO.EnemyTerritoryDamagePerSecond;
            bool trackEvents = SystemAPI.TryGetSingletonRW<ArenaEvents>(out var events);
            bool report = SystemAPI.TryGetSingletonBuffer<CombatEvent>(out var reports);
            territory.Refresh(cells);
            foreach (var (attack, affiliation, pose) in SystemAPI.Query<
                         RefRO<RobotAttack>, RefRO<ColorAffiliation>, RefRO<LocalTransform>>())
            {
                if (!attack.ValueRO.Legacy || attack.ValueRO.Kind != RobotKind.Tank) continue;
                var owner = affiliation.ValueRO.Color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                var cell = CellCoordinates.FromPosition(pose.ValueRO.Position.xy);
                if (territory.CanPaint(cell, owner)) territory.Apply(cell, owner);
            }

            using var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var (health, affiliation, pose, entity) in SystemAPI.Query<
                         RefRW<CombatHealth>, RefRO<ColorAffiliation>, RefRO<LocalTransform>>().WithEntityAccess())
            {
                var color = affiliation.ValueRO.Color;
                var stats = health.ValueRO;
                if (EntityManager.HasComponent<RobotIdentity>(entity))
                {
                    var enemy = color == AffiliationColor.Blue ? TerritoryOwner.Red : TerritoryOwner.Blue;
                    stats.OnEnemyTerritory = territory.Colors.TryGetValue(CellCoordinates.FromPosition(pose.ValueRO.Position.xy),
                        out var owner) && owner == enemy;
                    bool practiceHazard = rescue && entity == arena.Shooter;
                    bool insulated = EntityManager.HasComponent<RobotAttack>(entity) &&
                        EntityManager.GetComponentData<RobotAttack>(entity) is { Legacy: false, Kind: RobotRoles.Turtle };
                    if (!insulated && stats.OnEnemyTerritory && territoryDamage > 0 && (!training || practiceHazard))
                    {
                        stats.TerritoryTimer += SystemAPI.Time.DeltaTime;
                        while (stats.TerritoryTimer >= 1 && stats.Current > 0)
                        {
                            stats.TerritoryTimer -= 1;
                            stats.Damage(territoryDamage, SystemAPI.Time.ElapsedTime);
                            if (practiceHazard)
                            {
                                // The player may take as long as needed to edit the rescue rule.
                                stats.Current = math.max(stats.Current, stats.Maximum * 0.3f);
                                arena.HazardHit = true;
                            }
                        }
                    }
                    else stats.TerritoryTimer = 0;

                    if (practiceHazard && arena.HazardHit && !stats.OnEnemyTerritory &&
                        math.distancesq(pose.ValueRO.Position.xy, CellCoordinates.Center(TrainingArena.SafeCell)) <= 1f)
                        arena.Recovered = true;

                    health.ValueRW = stats;
                    if (report && (stats.Current <= 0 || stats.HitAt == SystemAPI.Time.ElapsedTime))
                        reports.Add(new CombatEvent
                        {
                            Subject = entity, Position = pose.ValueRO.Position.xy,
                            Player = EntityManager.GetComponentData<RobotIdentity>(entity).Player, Died = stats.Current <= 0
                        });
                    if (stats.Current <= 0)
                    {
                        if (trackEvents) events.ValueRW.RobotLosses++;
                        World.GetExistingSystemManaged<Programming.Execution.ProgramExecutorSystem>()
                            ?.OnRobotDeath(entity, SystemAPI.Time.ElapsedTime);
                        commands.DestroyEntity(entity);
                    }
                    else if (trackEvents && stats.HitAt == SystemAPI.Time.ElapsedTime)
                        events.ValueRW.RobotHits++;

                    continue;
                }

                if (report && stats.HitAt == SystemAPI.Time.ElapsedTime && stats.Current > 0)
                    reports.Add(new CombatEvent
                    {
                        Subject = entity, Position = pose.ValueRO.Position.xy,
                        Player = color == AffiliationColor.Blue ? 0 : 1
                    });
                if (stats.Current > 0) continue;
                if (color == AffiliationColor.Blue) match.ValueRW.BlueBaseDestroyed = true;
                if (color == AffiliationColor.Red) match.ValueRW.RedBaseDestroyed = true;
            }

            if (match.ValueRO.BlueBaseDestroyed || match.ValueRO.RedBaseDestroyed)
            {
                match.ValueRW.Running = false;
                match.ValueRW.Finished = true;
                foreach (var velocity in SystemAPI.Query<RefRW<PhysicsVelocity>>().WithAll<RobotIdentity>())
                    velocity.ValueRW = default;
            }

            if (rescue) SystemAPI.SetSingleton(arena);
            commands.Playback(EntityManager);
        }
    }
}

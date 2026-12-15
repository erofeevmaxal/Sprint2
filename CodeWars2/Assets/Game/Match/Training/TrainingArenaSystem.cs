using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using Sprint2.WorldObjects.Combat;
using Sprint2.WorldObjects.Selection;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class TrainingArenaSystem : SystemBase
    {
        private TrainingStage previousStage;
        private EntityQuery walls;
        private EntityQuery projectiles;

        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            walls = GetEntityQuery(typeof(Wall), typeof(ObjectReferenceId), typeof(LocalTransform));
            projectiles = GetEntityQuery(typeof(WorldObjects.Paint.PaintProjectile));
        }

        protected override void OnUpdate()
        {
            if (!TrainingSession.Active) return;
            var match = SystemAPI.GetSingletonEntity<MatchState>();
            var state = EntityManager.GetComponentData<MatchState>(match);
            if (TrainingSession.Practice)
            {
                if (state.Running && !EntityManager.HasComponent<PracticeRound>(match))
                    PracticeRoundSystem.Prepare(EntityManager, match);
                return;
            }

            if (!EntityManager.HasComponent<TrainingArena>(match))
            {
                if (state.Running) Prepare(match);
                return;
            }

            var arena = EntityManager.GetComponentData<TrainingArena>(match);
            if (TrainingSession.Chapter > 0)
            {
                UpdateCourse(match, ref arena);
                EntityManager.SetComponentData(match, arena);
                return;
            }
            if (!state.Running) return;
            var stage = TrainingSession.Stage;
            if (stage != previousStage)
            {
                if (stage == TrainingStage.PushWall) BeginPush(arena);
                if (stage == TrainingStage.Rescue) BeginRescue(ref arena);
                if (stage == TrainingStage.DefeatRobot) BeginEncounter(match, ref arena);
                if (stage == TrainingStage.DestroyBase) EntityManager.RemoveComponent<TrainingBaseShield>(arena.Base);
                previousStage = stage;
            }

            if (!arena.WallCharged && arena.Shooter != Entity.Null &&
                EntityManager.GetComponentData<WallPaint>(arena.Wall).Color == AffiliationColor.Blue)
            {
                arena.WallCharged = true;
                // Leave the successful assignment visible while the learner inspects the charged wall.
                var attack = EntityManager.GetComponentData<RobotAttack>(arena.Shooter);
                attack.ReadyAt = double.PositiveInfinity;
                EntityManager.SetComponentData(arena.Shooter, attack);
                EntityManager.SetComponentData(arena.Wall, new PhysicsVelocity());
                EntityManager.DestroyEntity(projectiles);
            }
            if (stage == TrainingStage.DefeatRobot && arena.Enemy != Entity.Null && !EntityManager.Exists(arena.Enemy))
                arena.EnemyDestroyed = true;
            EntityManager.SetComponentData(match, arena);
        }

        private void Prepare(Entity match)
        {
            var arena = new TrainingArena();
            foreach (var (team, entity) in SystemAPI.Query<RefRO<ColorAffiliation>>()
                         .WithAll<StartingTerritory>().WithEntityAccess())
                if (team.ValueRO.Color == AffiliationColor.Red) arena.Base = entity;
            using var figures = walls.ToEntityArray(Allocator.Temp);
            foreach (var entity in figures)
                if (EntityManager.GetComponentData<ObjectReferenceId>(entity).Value == 20010)
                    arena.Wall = entity;
            if (arena.Base == Entity.Null || arena.Wall == Entity.Null) return;

            // Guided exercises use a clear firing lane across the centre of the field.
            foreach (var pose in SystemAPI.Query<RefRW<LocalTransform>>().WithAll<ArenaDivider>())
                pose.ValueRW.Position.y += 64;

            foreach (var entity in figures)
            {
                if (entity == arena.Wall) continue;
                // Keep the authored render children with the wall, outside the playable field.
                var pose = EntityManager.GetComponentData<LocalTransform>(entity);
                pose.Position.y += 64;
                EntityManager.SetComponentData(entity, pose);
            }
            PositionWall(arena.Wall);
            var paint = EntityManager.GetComponentData<WallPaint>(arena.Wall);
            paint.Blue = paint.Red = 0;
            EntityManager.SetComponentData(arena.Wall, paint);
            EntityManager.SetComponentData(arena.Wall, new ColorAffiliation { Color = AffiliationColor.Neutral });

            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRW<CellOwner>>())
            {
                if (cell.ValueRO.Blocked) continue;
                owner.ValueRW.Value = cell.ValueRO.Coordinate.x < TrainingArena.FirstRedColumn
                    ? TerritoryOwner.Blue : TerritoryOwner.Red;
            }
            var funds = EntityManager.GetBuffer<PlayerDeployment>(match);
            var balance = EntityManager.GetComponentData<RoundRoster>(match);
            funds[0] = new PlayerDeployment { Elixir = balance.MaxElixir };
            EntityManager.SetComponentData(arena.Base, CombatHealth.Full(30));
            EntityManager.AddComponent<TrainingBaseShield>(arena.Base);
            previousStage = TrainingSession.Stage;
            arena.Ready = true;
            if (TrainingSession.Chapter > 0)
            {
                EntityManager.AddComponent<CourseObservation>(match);
                SetUpExercise(match, ref arena);
            }
            else PrepareFoundationStep(match, ref arena, TrainingSession.EntryStage);
            EntityManager.AddComponentData(match, arena);
        }

        private void PositionWall(Entity wall)
        {
            var pose = EntityManager.GetComponentData<LocalTransform>(wall);
            pose.Position.xy = TrainingArena.WallStart;
            pose.Rotation = quaternion.identity;
            EntityManager.SetComponentData(wall, pose);
            EntityManager.SetComponentData(wall, new PhysicsVelocity());
        }
    }
}

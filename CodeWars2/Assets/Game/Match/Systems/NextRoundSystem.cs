using Sprint2.Affiliation;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Selection;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class NextRoundSystem : SystemBase
    {
        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<RoundRoster>();
        }

        protected override void OnUpdate()
        {
            var state = SystemAPI.GetSingleton<MatchState>();
            if (!state.Finished || !SystemAPI.GetSingleton<RoundResult>().Counted
                || (!state.NextRoundRequested && !state.SurrenderRequested)) return;

            ResetRobots();
            ResetExecutors();
            ClearProjectiles();

            var prefab = SystemAPI.GetSingleton<RoundRoster>().RobotPrefab;
            for (int player = 0; player < 2; player++) Spawn(prefab, player, state.RobotsPerPlayer);

            state.RoundNumber++;
            state.RobotsPerPlayer++;
            state.Finished = state.Running = state.SurrenderRequested = state.NextRoundRequested = false;
            var settings = SystemAPI.GetSingleton<LocalMatchSettings>();
            state.PlayerOneReady = settings.OpponentStartsReady && settings.Player != 0;
            state.PlayerTwoReady = settings.OpponentStartsReady && settings.Player != 1;
            SystemAPI.SetSingleton(state);

            var clock = SystemAPI.GetSingleton<RoundClock>();
            clock.Elapsed = 0;
            clock.Remaining = clock.Duration;
            SystemAPI.SetSingleton(clock);
            SystemAPI.SetSingleton(new RoundResult());
            SystemAPI.GetSingletonBuffer<ScoredCell>().Clear();
        }

        private void ResetRobots()
        {
            foreach (var (home, pose, velocity) in SystemAPI.Query<RefRO<RobotHome>, RefRW<LocalTransform>, RefRW<PhysicsVelocity>>())
            {
                pose.ValueRW = home.ValueRO.Pose;
                velocity.ValueRW = default;
            }

            foreach (var weapon in SystemAPI.Query<RefRW<RobotWeapon>>())
            {
                weapon.ValueRW.Continuous = weapon.ValueRW.SingleRequested = false;
                weapon.ValueRW.SalvosLeft = 0;
                weapon.ValueRW.ReadyAt = weapon.ValueRW.NextSalvoAt = 0;
                weapon.ValueRW.Target = Entity.Null;
            }
        }

        private void ResetExecutors()
        {
            foreach (var (execution, route, entity) in SystemAPI.Query<ProgramExecution, RobotRoute>().WithEntityAccess())
            {
                execution.SetProgram(execution.Program);
                route.Clear();
                EntityManager.SetComponentData(entity, new ActionProgress());
                EntityManager.SetComponentData(entity, new PlayerProgramInput());
                EntityManager.SetComponentEnabled<MoveIntent>(entity, false);
                EntityManager.SetComponentEnabled<TurnIntent>(entity, false);
                EntityManager.SetComponentEnabled<NavigateIntent>(entity, false);
            }
        }

        private void ClearProjectiles()
        {
            using var query = EntityManager.CreateEntityQuery(typeof(PaintProjectile));
            EntityManager.DestroyEntity(query);
        }

        private void Spawn(Entity prefab, int player, int slot)
        {
            var robot = EntityManager.Instantiate(prefab);
            EntityManager.SetComponentData(robot, new RobotIdentity { Player = player, Slot = slot });
            EntityManager.SetComponentData(robot, new ObjectReferenceId { Value = 10000 + player * 100 + slot });
            EntityManager.SetComponentData(robot, new ColorAffiliation
            {
                Color = player == 0 ? AffiliationColor.Blue : AffiliationColor.Red
            });

            var pose = EntityManager.GetComponentData<LocalTransform>(robot);
            foreach (var (identity, home) in SystemAPI.Query<RefRO<RobotIdentity>, RefRO<RobotHome>>())
            {
                if (identity.ValueRO.Player != player || identity.ValueRO.Slot != 0) continue;
                pose = home.ValueRO.Pose;
                pose.Position += new float3((player == 0 ? 1 : -1) * (slot / 2) * 1.5f,
                    slot % 2 == 0 ? 0 : -3, 0);
                break;
            }
            EntityManager.SetComponentData(robot, pose);
            EntityManager.SetComponentData(robot, new RobotHome { Pose = pose });
            EntityManager.SetComponentData(robot, new ProgramExecutor { Robot = robot, Player = player, ProgramSlot = slot });
            // Each prefab instance owns its execution state and route.
            EntityManager.SetComponentData(robot, new ProgramExecution());
            EntityManager.SetComponentData(robot, new RobotRoute());
        }
    }
}

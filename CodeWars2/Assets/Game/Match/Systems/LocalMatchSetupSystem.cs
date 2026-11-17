using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Unity.Collections;
using Unity.Entities;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class LocalMatchSetupSystem : SystemBase
    {
        private Entity initializedMatch;

        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<LocalMatchSettings>();
        }

        protected override void OnUpdate()
        {
            var entity = SystemAPI.GetSingletonEntity<MatchState>();
            if (entity == initializedMatch) return;
            initializedMatch = entity;

            var settings = SystemAPI.GetSingleton<LocalMatchSettings>();
            if (!settings.OpponentStartsReady) return;

            var state = SystemAPI.GetSingletonRW<MatchState>();
            if (settings.Player == 0) state.ValueRW.PlayerTwoReady = true;
            else state.ValueRW.PlayerOneReady = true;

            state.ValueRW.Accumulation = SoloSession.Accumulation;
            if (!state.ValueRO.Accumulation) return;
            state.ValueRW.RobotsPerPlayer = 1;

            using var executors = EntityManager.CreateEntityQuery(typeof(ProgramExecutor));
            using var executorEntities = executors.ToEntityArray(Allocator.Temp);
            foreach (var executor in executorEntities)
                if (EntityManager.GetComponentData<ProgramExecutor>(executor).ProgramSlot > 0)
                    EntityManager.DestroyEntity(executor);

            using var robots = EntityManager.CreateEntityQuery(typeof(RobotIdentity));
            using var robotEntities = robots.ToEntityArray(Allocator.Temp);
            foreach (var robot in robotEntities)
                if (EntityManager.GetComponentData<RobotIdentity>(robot).Slot > 0)
                    EntityManager.DestroyEntity(robot);
        }
    }
}

using Sprint2.Arena.Cells;
using Unity.Entities;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class RoundStartSystem : SystemBase
    {
        protected override void OnCreate() => RequireForUpdate<MatchState>();

        protected override void OnUpdate()
        {
            var state = SystemAPI.GetSingletonRW<MatchState>();
            if (state.ValueRO.Running || state.ValueRO.Finished) return;

            int bases = 0;
            foreach (var territory in SystemAPI.Query<RefRO<StartingTerritory>>())
                if (territory.ValueRO.Seeded) bases++;
            if (bases != 2) return;
            if (Training.TrainingSession.Active) state.ValueRW.ScoreIntervalSeconds = 0;
            state.ValueRW.Running = true;
        }
    }
}

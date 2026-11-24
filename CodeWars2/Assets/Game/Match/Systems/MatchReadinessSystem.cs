using Sprint2.Arena.Cells;
using Unity.Entities;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class MatchReadinessSystem : SystemBase
    {
        protected override void OnCreate() => RequireForUpdate<MatchState>();

        protected override void OnUpdate()
        {
            var state = SystemAPI.GetSingletonRW<MatchState>();
            if (state.ValueRO.Running || state.ValueRO.Finished) return;

            if (!state.ValueRO.PlayerOneReady || !state.ValueRO.PlayerTwoReady) return;
            int bases = 0;
            foreach (var territory in SystemAPI.Query<RefRO<StartingTerritory>>())
                if (territory.ValueRO.Seeded) bases++;
            if (bases == 2) state.ValueRW.Running = true;
        }
    }
}

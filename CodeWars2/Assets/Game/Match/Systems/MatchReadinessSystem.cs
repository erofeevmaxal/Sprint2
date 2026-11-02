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

            if (state.ValueRO.Solo)
            {
                if (state.ValueRO.LocalPlayer == 0) state.ValueRW.PlayerTwoReady = true;
                else state.ValueRW.PlayerOneReady = true;
            }

            if (state.ValueRO.PlayerOneReady && state.ValueRO.PlayerTwoReady)
                state.ValueRW.Running = true;
        }
    }
}

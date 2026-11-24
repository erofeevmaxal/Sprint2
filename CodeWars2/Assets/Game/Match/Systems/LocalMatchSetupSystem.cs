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
            var state = SystemAPI.GetSingletonRW<MatchState>();
            state.ValueRW.PlayerOneReady = settings.OpponentStartsReady && settings.Player != 0;
            state.ValueRW.PlayerTwoReady = settings.OpponentStartsReady && settings.Player != 1;
        }
    }
}

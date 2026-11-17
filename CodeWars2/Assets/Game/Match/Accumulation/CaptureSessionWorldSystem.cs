using Unity.Entities;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class CaptureSessionWorldSystem : SystemBase
    {
        protected override void OnCreate() => RequireForUpdate<MatchState>();

        protected override void OnUpdate()
        {
            var state = SystemAPI.GetSingleton<MatchState>();
            if (!state.Accumulation) return;
            var entity = SystemAPI.GetSingletonEntity<MatchState>();
            if (!EntityManager.HasComponent<SessionWorldSnapshot>(entity))
                EntityManager.AddComponentObject(entity, new SessionWorldSnapshot());
            var snapshot = EntityManager.GetComponentObject<SessionWorldSnapshot>(entity);
            if (snapshot.RoundNumber == state.RoundNumber) return;
            snapshot.Capture(EntityManager);
            snapshot.RoundNumber = state.RoundNumber;
        }
    }
}

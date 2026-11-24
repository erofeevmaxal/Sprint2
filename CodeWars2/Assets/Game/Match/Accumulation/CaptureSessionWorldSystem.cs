using Sprint2.Arena.Cells;
using Unity.Entities;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class CaptureSessionWorldSystem : SystemBase
    {
        protected override void OnCreate() => RequireForUpdate<MatchState>();

        protected override void OnUpdate()
        {
            int seedCount = 0;
            foreach (var territory in SystemAPI.Query<RefRO<StartingTerritory>>())
                if (territory.ValueRO.Seeded) seedCount++;
            if (seedCount < 2) return;

            var state = SystemAPI.GetSingleton<MatchState>();
            var entity = SystemAPI.GetSingletonEntity<MatchState>();
            if (!EntityManager.HasComponent<SessionWorldSnapshot>(entity))
                EntityManager.AddComponentObject(entity, new SessionWorldSnapshot());
            var snapshot = EntityManager.GetComponentObject<SessionWorldSnapshot>(entity);
            if (snapshot.RoundNumber != 0) return;
            snapshot.Capture(EntityManager);
            snapshot.RoundNumber = state.RoundNumber;
        }
    }
}

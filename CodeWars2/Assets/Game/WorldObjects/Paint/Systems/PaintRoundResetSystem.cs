using Sprint2.Match;
using Unity.Entities;

namespace Sprint2.WorldObjects.Paint
{
    [DisableAutoCreation]
    public partial class PaintRoundResetSystem : SystemBase
    {
        protected override void OnCreate() => RequireForUpdate<MatchState>();

        protected override void OnUpdate()
        {
            if (!SystemAPI.GetSingleton<MatchState>().Finished) return;
            foreach (var source in SystemAPI.Query<RefRW<PaintSource>>())
            {
                if (source.ValueRO.RoundReset) continue;
                source.ValueRW.Amount = source.ValueRO.Initial;
                source.ValueRW.RoundReset = true;
            }
        }
    }
}

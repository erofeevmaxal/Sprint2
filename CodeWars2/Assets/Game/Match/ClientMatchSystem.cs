using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial struct ClientMatchSystem : ISystem
    {
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<MatchState>();

        public void OnUpdate(ref SystemState state)
        {
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var (snapshot, entity) in SystemAPI.Query<RefRO<MatchSnapshot>>()
                         .WithAll<ReceiveRpcCommandRequest>().WithEntityAccess())
            {
                var value = snapshot.ValueRO;
                SystemAPI.SetSingleton(new MatchState
                {
                    Phase = value.Phase, Round = value.Round, ReadyMask = value.ReadyMask,
                    RemainingSeconds = value.RemainingSeconds, FlagCaptured = value.FlagCaptured,
                    FirstScore = value.FirstScore, SecondScore = value.SecondScore, RoundWinner = value.RoundWinner
                });
                commands.DestroyEntity(entity);
            }
            commands.Playback(state.EntityManager);
        }
    }
}

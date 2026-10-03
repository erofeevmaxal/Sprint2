using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

namespace Sprint2.Lobby
{
    [DisableAutoCreation]
    public partial struct ClientLobbySystem : ISystem
    {
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<LobbyState>();

        public void OnUpdate(ref SystemState state)
        {
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var (snapshot, entity) in SystemAPI.Query<RefRO<LobbySnapshot>>()
                         .WithAll<ReceiveRpcCommandRequest>().WithEntityAccess())
            {
                var value = snapshot.ValueRO;
                SystemAPI.SetSingleton(new LobbyState
                {
                    HostId = value.HostId, FirstPlayerId = value.FirstPlayerId,
                    SecondPlayerId = value.SecondPlayerId, ReadyMask = value.ReadyMask,
                    Mode = value.Mode, Phase = value.Phase
                });
                commands.DestroyEntity(entity);
            }
            commands.Playback(state.EntityManager);
        }
    }
}

using Sprint2.Lobby;
using Sprint2.Practice;
using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;

namespace Sprint2.Networking
{
    [DisableAutoCreation]
    public partial struct ServerJoinSystem : ISystem
    {
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<LobbyState>();

        public void OnUpdate(ref SystemState state)
        {
            var lobby = SystemAPI.GetSingleton<LobbyState>();
            int occupied = SystemAPI.GetSingleton<PracticeOpponent>().Enabled ? 2 : 0;
            foreach (var member in SystemAPI.Query<RefRO<LobbyMember>>().WithAll<NetworkId>())
                occupied |= 1 << member.ValueRO.Slot;

            using var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var (request, entity) in SystemAPI.Query<RefRO<ReceiveRpcCommandRequest>>()
                         .WithAll<JoinGameRequest>().WithEntityAccess())
            {
                Entity connection = request.ValueRO.SourceConnection;
                commands.DestroyEntity(entity);
                if (!state.EntityManager.HasComponent<NetworkId>(connection) ||
                    state.EntityManager.HasComponent<LobbyMember>(connection)) continue;

                int slot = (occupied & 1) == 0 ? 0 : 1;
                if (occupied == 3 || lobby.Phase != MatchPhase.Lobby)
                {
                    commands.AddComponent(connection, new NetworkStreamRequestDisconnect());
                    continue;
                }

                occupied |= 1 << slot;
                commands.AddComponent(connection, new LobbyMember { Slot = slot });
                commands.AddComponent<NetworkStreamInGame>(connection);
            }
            commands.Playback(state.EntityManager);
        }
    }
}

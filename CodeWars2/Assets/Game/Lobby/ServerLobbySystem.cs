using Unity.Collections;
using Unity.Entities;
using Unity.NetCode;
using Sprint2.Practice;

namespace Sprint2.Lobby
{
    [DisableAutoCreation]
    public partial struct ServerLobbySystem : ISystem
    {
        private LobbyState lastSent;
        private bool sent;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<LobbyState>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var lobby = SystemAPI.GetSingleton<LobbyState>();
            using var commands = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (ready, rpc, entity) in SystemAPI.Query<RefRO<SetLobbyReadyRequest>,
                         RefRO<ReceiveRpcCommandRequest>>().WithEntityAccess())
            {
                Entity connection = rpc.ValueRO.SourceConnection;
                if (lobby.Phase == MatchPhase.Lobby && state.EntityManager.HasComponent<LobbyMember>(connection))
                {
                    var member = state.EntityManager.GetComponentData<LobbyMember>(connection);
                    member.Ready = ready.ValueRO.Ready;
                    state.EntityManager.SetComponentData(connection, member);
                }
                commands.DestroyEntity(entity);
            }

            foreach (var (mode, rpc, entity) in SystemAPI.Query<RefRO<SelectGameModeRequest>,
                         RefRO<ReceiveRpcCommandRequest>>().WithEntityAccess())
            {
                if (lobby.Phase == MatchPhase.Lobby && IsHost(ref state, rpc.ValueRO.SourceConnection, lobby.HostId)
                    && mode.ValueRO.Mode == GameMode.CaptureTheFlag)
                    lobby.Mode = mode.ValueRO.Mode;
                commands.DestroyEntity(entity);
            }

            lobby.FirstPlayerId = 0;
            lobby.SecondPlayerId = 0;
            lobby.ReadyMask = 0;
            foreach (var (id, member) in SystemAPI.Query<RefRO<NetworkId>, RefRO<LobbyMember>>()
                         .WithNone<NetworkStreamRequestDisconnect>())
            {
                if (member.ValueRO.Slot == 0) lobby.FirstPlayerId = id.ValueRO.Value;
                else lobby.SecondPlayerId = id.ValueRO.Value;
                if (member.ValueRO.Ready) lobby.ReadyMask |= (byte)(1 << member.ValueRO.Slot);
            }

            if (SystemAPI.GetSingleton<PracticeOpponent>().Enabled)
            {
                lobby.SecondPlayerId = PracticeOpponent.PlayerId;
                lobby.ReadyMask |= 2;
                if (lobby.Phase == MatchPhase.Lobby && lobby.FirstPlayerId != 0 &&
                    lobby.HostId == lobby.FirstPlayerId)
                {
                    lobby.ReadyMask |= 1;
                    lobby.Phase = MatchPhase.Programming;
                }
            }

            foreach (var (rpc, entity) in SystemAPI.Query<RefRO<ReceiveRpcCommandRequest>>()
                         .WithAll<StartMatchRequest>().WithEntityAccess())
            {
                if (lobby.CanStart && IsHost(ref state, rpc.ValueRO.SourceConnection, lobby.HostId))
                    lobby.Phase = MatchPhase.Programming;
                commands.DestroyEntity(entity);
            }

            SystemAPI.SetSingleton(lobby);
            if (!sent || !lobby.Equals(lastSent))
            {
                foreach (var (_, connection) in SystemAPI.Query<RefRO<LobbyMember>>()
                             .WithAll<NetworkId>().WithEntityAccess())
                {
                    Entity message = commands.CreateEntity();
                    commands.AddComponent(message, new LobbySnapshot
                    {
                        HostId = lobby.HostId, FirstPlayerId = lobby.FirstPlayerId,
                        SecondPlayerId = lobby.SecondPlayerId, ReadyMask = lobby.ReadyMask,
                        Mode = lobby.Mode, Phase = lobby.Phase
                    });
                    commands.AddComponent(message, new SendRpcCommandRequest { TargetConnection = connection });
                }
                lastSent = lobby;
                sent = true;
            }
            commands.Playback(state.EntityManager);
        }

        private static bool IsHost(ref SystemState state, Entity connection, int hostId)
        {
            return hostId != 0 && state.EntityManager.HasComponent<LobbyMember>(connection) &&
                   state.EntityManager.HasComponent<NetworkId>(connection) &&
                   state.EntityManager.GetComponentData<NetworkId>(connection).Value == hostId;
        }
    }
}

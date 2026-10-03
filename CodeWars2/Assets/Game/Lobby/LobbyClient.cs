using Sprint2.Networking;
using Unity.Entities;
using Unity.NetCode;

namespace Sprint2.Lobby
{
    public static class LobbyClient
    {
        public static bool TryRead(LocalSession session, out LobbyState lobby, out int id)
        {
            lobby = default;
            id = 0;
            if (session?.Client == null || !session.Client.IsCreated) return false;
            var manager = session.Client.EntityManager;
            using var state = manager.CreateEntityQuery(typeof(LobbyState));
            using var connection = manager.CreateEntityQuery(typeof(NetworkId));
            if (state.IsEmptyIgnoreFilter || connection.IsEmptyIgnoreFilter) return false;
            lobby = state.GetSingleton<LobbyState>();
            id = connection.GetSingleton<NetworkId>().Value;
            return id == lobby.FirstPlayerId || id == lobby.SecondPlayerId;
        }

        public static void Send<T>(LocalSession session, T request) where T : unmanaged, IRpcCommand
        {
            if (session?.Client == null || !session.Client.IsCreated) return;
            var manager = session.Client.EntityManager;
            using var connections = manager.CreateEntityQuery(typeof(NetworkId));
            if (connections.IsEmptyIgnoreFilter) return;
            Entity entity = manager.CreateEntity(typeof(T), typeof(SendRpcCommandRequest));
            if (!TypeManager.GetTypeIndex<T>().IsZeroSized)
                manager.SetComponentData(entity, request);
            manager.SetComponentData(entity, new SendRpcCommandRequest
            {
                TargetConnection = connections.GetSingletonEntity()
            });
        }
    }
}

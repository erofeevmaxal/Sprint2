using System;
using Sprint2.Lobby;
using Sprint2.Practice;
using Unity.Entities;
using Unity.NetCode;
using Unity.Networking.Transport;
using Unity.Scenes;

namespace Sprint2.Networking
{
    public sealed class LocalSession : IDisposable
    {
        public const ushort Port = 7979;
        public World Client { get; private set; }
        public World Server { get; private set; }
        public bool NetworkStarted { get; private set; }

        private World previousWorld;
        private Entity clientScene;
        private Entity serverScene;
        private bool practice;

        // Bind the local host identity from its actual client connection, never from an RPC claim.
        public void BindHost()
        {
            if (Server == null || !Server.IsCreated || Client == null || !Client.IsCreated) return;
            using var identity = Client.EntityManager.CreateEntityQuery(typeof(NetworkId));
            using var state = Server.EntityManager.CreateEntityQuery(typeof(LobbyState));
            if (identity.IsEmptyIgnoreFilter || state.IsEmptyIgnoreFilter) return;
            var lobby = state.GetSingleton<LobbyState>();
            if (lobby.HostId != 0) return;
            lobby.HostId = identity.GetSingleton<NetworkId>().Value;
            Server.EntityManager.SetComponentData(state.GetSingletonEntity(), lobby);
        }

        public bool Start(bool host, Unity.Entities.Hash128 scene, bool practice = false)
        {
            this.practice = practice;
            previousWorld = World.DefaultGameObjectInjectionWorld;

            if (host)
            {
                Server = ClientServerBootstrap.CreateServerWorld("Game Server");
                using var query = Server.EntityManager.CreateEntityQuery(typeof(NetworkStreamDriver));
                bool listening = query.GetSingletonRW<NetworkStreamDriver>().ValueRW
                    .Listen(NetworkEndpoint.LoopbackIpv4.WithPort(Port));
                if (!listening)
                {
                    Dispose();
                    return false;
                }

                serverScene = SceneSystem.LoadSceneAsync(Server.Unmanaged, scene);
            }

            Client = ClientServerBootstrap.CreateClientWorld("Game Client");
            World.DefaultGameObjectInjectionWorld = Client;
            clientScene = SceneSystem.LoadSceneAsync(Client.Unmanaged, scene);
            return true;
        }

        // Scene streaming and UI activation must finish before clock synchronization starts.
        public bool TryConnect()
        {
            if (NetworkStarted) return true;
            if (!SceneSystem.IsSceneLoaded(Client.Unmanaged, clientScene) ||
                (Server != null && !SceneSystem.IsSceneLoaded(Server.Unmanaged, serverScene))) return false;

            if (Server != null)
            {
                using var opponent = Server.EntityManager.CreateEntityQuery(typeof(PracticeOpponent));
                Server.EntityManager.SetComponentData(opponent.GetSingletonEntity(),
                    new PracticeOpponent { Enabled = practice });
            }

            using var clientQuery = Client.EntityManager.CreateEntityQuery(typeof(NetworkStreamDriver));
            clientQuery.GetSingletonRW<NetworkStreamDriver>().ValueRW
                .Connect(Client.EntityManager, NetworkEndpoint.LoopbackIpv4.WithPort(Port));
            NetworkStarted = true;
            return true;
        }

        public void Dispose()
        {
            if (Client != null && Client.IsCreated) Client.Dispose();
            if (Server != null && Server.IsCreated) Server.Dispose();
            Client = null;
            Server = null;
            NetworkStarted = false;
            if (previousWorld != null && previousWorld.IsCreated)
                World.DefaultGameObjectInjectionWorld = previousWorld;
        }
    }
}

using Sprint2.Composition;
using Unity.Entities;
using Unity.NetCode;
using Unity.Networking.Transport;
using Unity.Scenes;
using UnityEngine;

namespace Sprint2.Multiplayer
{
    internal static class LanSession
    {
        internal const ushort Port = 7979;
        internal static World Network { get; private set; }
        internal static bool Active => Network != null && Network.IsCreated;
        internal static bool Client => Active && !Host;
        internal static bool Host { get; private set; }
        internal static bool Joined;
        internal static string Error;
        internal static float Started;
        internal static LanExchangeSystem Exchange => World.DefaultGameObjectInjectionWorld
            .GetExistingSystemManaged<LanExchangeSystem>();

        internal static bool Open(bool host, string ip)
        {
            var endpoint = NetworkEndpoint.AnyIpv4.WithPort(Port);
            if (!host && !NetworkEndpoint.TryParse(ip, Port, out endpoint)) return false;

            Host = host;
            Error = null;
            Started = Time.realtimeSinceStartup;
            Network = host ? ClientServerBootstrap.CreateServerWorld("LAN Server")
                : ClientServerBootstrap.CreateClientWorld("LAN Client");

            // Only the gameplay world loads the arena and owns its physics.
            Network.GetExistingSystemManaged<SceneSystemGroup>().Enabled = false;
            Network.EntityManager.CreateSingleton(new GameProtocolVersion { Version = 1 });
            using var query = Network.EntityManager.CreateEntityQuery(typeof(NetworkStreamDriver));
            var driver = query.GetSingletonRW<NetworkStreamDriver>();
            if (host) return driver.ValueRW.Listen(endpoint);
            driver.ValueRW.Connect(Network.EntityManager, endpoint);
            return true;
        }

        internal static void Close()
        {
            if (Active)
            {
                ScriptBehaviourUpdateOrder.RemoveWorldFromCurrentPlayerLoop(Network);
                Network.Dispose();
            }
            Network = null;
            Joined = false;
            Error = null;
        }
    }
}

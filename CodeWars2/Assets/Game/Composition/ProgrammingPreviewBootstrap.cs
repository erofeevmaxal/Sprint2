using Unity.Entities;
using Unity.NetCode;
using UnityEngine;

namespace Sprint2.Composition
{
    public sealed class ProgrammingPreviewBootstrap : ClientServerBootstrap
    {
        private static World localWorld;

        public override bool Initialize(string defaultWorldName)
        {
            Multiplayer.LanSession.Close();
            Application.runInBackground = true;
            AutoConnectPort = 0;
            CreateSession(defaultWorldName);
            return true;
        }

        // Scene unloading removes baked entities. Spawned robots, effects and system caches live in the world.
        internal static void ResetLocalSession()
        {
            if (localWorld == null || !localWorld.IsCreated || World.DefaultGameObjectInjectionWorld != localWorld) return;
            string name = localWorld.Name;
            ScriptBehaviourUpdateOrder.RemoveWorldFromCurrentPlayerLoop(localWorld);
            localWorld.Dispose();
            CreateSession(name);
        }

        private static void CreateSession(string name)
        {
            localWorld = CreateLocalWorld(name);
            SimulationComposition.InstallLocal(localWorld);
        }
    }
}

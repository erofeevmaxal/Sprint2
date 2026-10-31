using Unity.NetCode;
using UnityEngine;

namespace Sprint2.Composition
{
    public sealed class ProgrammingPreviewBootstrap : ClientServerBootstrap
    {
        public override bool Initialize(string defaultWorldName)
        {
            Application.runInBackground = true;
            AutoConnectPort = 0;
            var world = CreateLocalWorld(defaultWorldName);
            ProgrammingSimulationSystems.Register(world);
            return true;
        }
    }
}

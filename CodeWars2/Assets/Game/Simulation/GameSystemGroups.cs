using Sprint2.Networking;
using Sprint2.Flags;
using Sprint2.Players;
using Sprint2.Lobby;
using Sprint2.Match;
using Sprint2.Units;
using Sprint2.Programming;
using Unity.Entities;
using Unity.NetCode;
using Unity.Transforms;

namespace Sprint2.Simulation
{
    // All game system registration and execution order lives here.
    [WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation)]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class ClientGameGroup : ComponentSystemGroup
    {
        protected override void OnCreate()
        {
            base.OnCreate();
            EnableSystemSorting = false;
            AddSystemToUpdateList(World.GetOrCreateSystem<ClientJoinSystem>());
            AddSystemToUpdateList(World.GetOrCreateSystem<ClientLobbySystem>());
            AddSystemToUpdateList(World.GetOrCreateSystem<ClientMatchSystem>());
        }
    }

    [WorldSystemFilter(WorldSystemFilterFlags.ServerSimulation)]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(TransformSystemGroup))]
    public partial class ServerGameGroup : ComponentSystemGroup
    {
        protected override void OnCreate()
        {
            base.OnCreate();
            EnableSystemSorting = false;
            AddSystemToUpdateList(World.GetOrCreateSystem<ServerJoinSystem>());
            AddSystemToUpdateList(World.GetOrCreateSystem<ServerLobbySystem>());
            AddSystemToUpdateList(World.GetOrCreateSystem<ServerProgramSystem>());
            AddSystemToUpdateList(World.GetOrCreateSystem<ServerMatchSystem>());
            AddSystemToUpdateList(World.GetOrCreateSystem<ServerUnitSpawnSystem>());
            AddSystemToUpdateList(World.GetOrCreateSystem<ServerProgramExecutionSystem>());
            AddSystemToUpdateList(World.GetOrCreateSystem<ServerFlagSystem>());
        }
    }
}

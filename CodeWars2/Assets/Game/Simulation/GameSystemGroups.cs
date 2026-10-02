using Sprint2.Networking;
using Sprint2.Players;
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
            AddSystemToUpdateList(World.GetOrCreateSystem<ClientJoinSystem>());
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
            AddSystemToUpdateList(World.GetOrCreateSystem<SquarePatrolSystem>());
        }
    }
}

using Unity.Entities;

namespace Sprint2.Composition
{
    [DisableAutoCreation]
    public partial class RobotSimulationGroup : ComponentSystemGroup
    {
        public RobotSimulationGroup() => EnableSystemSorting = false;
    }
}

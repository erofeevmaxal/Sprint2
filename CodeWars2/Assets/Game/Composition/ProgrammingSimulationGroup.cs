using Unity.Entities;

namespace Sprint2.Composition
{
    [DisableAutoCreation]
    public partial class ProgrammingSimulationGroup : ComponentSystemGroup
    {
        protected override void OnCreate()
        {
            base.OnCreate();
            EnableSystemSorting = false;
        }
    }
}

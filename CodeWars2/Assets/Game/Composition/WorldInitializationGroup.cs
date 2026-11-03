using Unity.Entities;
using Unity.Scenes;

namespace Sprint2.Composition
{
    [DisableAutoCreation]
    [UpdateAfter(typeof(SceneSystemGroup))]
    public partial class WorldInitializationGroup : ComponentSystemGroup
    {
        public WorldInitializationGroup() => EnableSystemSorting = false;
    }
}

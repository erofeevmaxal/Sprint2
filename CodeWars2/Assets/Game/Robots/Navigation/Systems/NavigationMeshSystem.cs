using Unity.Entities;
using UnityEngine.AI;

namespace Sprint2.Robots.Navigation
{
    [DisableAutoCreation]
    public partial class NavigationMeshSystem : SystemBase
    {
        private NavMeshDataInstance instance;
        private NavMeshData current;

        protected override void OnCreate() => RequireForUpdate<ArenaNavigation>();

        protected override void OnUpdate()
        {
            var data = SystemAPI.GetSingleton<ArenaNavigation>().Data.Value;
            if (data == current) return;
            if (instance.valid) instance.Remove();
            current = data;
            if (current != null) instance = NavMesh.AddNavMeshData(current);
        }

        protected override void OnDestroy()
        {
            if (instance.valid) instance.Remove();
        }
    }
}

using Unity.Entities;
using UnityEngine;
using UnityEngine.AI;

namespace Sprint2.Robots.Navigation
{
    public struct ArenaNavigation : IComponentData
    {
        public UnityObjectRef<NavMeshData> Data;
    }

    public sealed class ArenaNavigationAuthoring : MonoBehaviour
    {
        public NavMeshData Data;

        private sealed class NavigationBaker : Baker<ArenaNavigationAuthoring>
        {
            public override void Bake(ArenaNavigationAuthoring authoring)
            {
                if (authoring.Data == null) return;
                DependsOn(authoring.Data);
                AddComponent(GetEntity(TransformUsageFlags.None), new ArenaNavigation { Data = authoring.Data });
            }
        }
    }
}

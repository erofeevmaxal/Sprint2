using Unity.Entities;
using UnityEngine;
using UnityEngine.AI;

namespace Sprint2.Robots.Navigation
{
    public struct ArenaNavigation : IComponentData
    {
        public UnityObjectRef<NavMeshData> Data;
        public UnityObjectRef<Mesh> Floor;
    }

    public sealed class ArenaNavigationAuthoring : MonoBehaviour
    {
        public NavMeshData Data;
        public Mesh Floor;

        private sealed class NavigationBaker : Baker<ArenaNavigationAuthoring>
        {
            public override void Bake(ArenaNavigationAuthoring authoring)
            {
                if (authoring.Data == null) return;
                DependsOn(authoring.Data);
                DependsOn(authoring.Floor);
                AddComponent(GetEntity(TransformUsageFlags.None), new ArenaNavigation { Data = authoring.Data, Floor = authoring.Floor });
            }
        }
    }
}

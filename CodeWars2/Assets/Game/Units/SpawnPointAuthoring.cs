using Unity.Entities;
using UnityEngine;

namespace Sprint2.Units
{
    public sealed class SpawnPointAuthoring : MonoBehaviour
    {
        public GameObject Prefab;
        public int Slot;
        public int Index;

        private sealed class Baker : Baker<SpawnPointAuthoring>
        {
            public override void Bake(SpawnPointAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new SpawnPoint
                {
                    Prefab = GetEntity(authoring.Prefab, TransformUsageFlags.Dynamic),
                    Slot = authoring.Slot,
                    Index = authoring.Index,
                    Position = authoring.transform.position,
                    Rotation = authoring.transform.rotation
                });
                AddComponent<SpawnedUnit>(entity);
            }
        }
    }
}

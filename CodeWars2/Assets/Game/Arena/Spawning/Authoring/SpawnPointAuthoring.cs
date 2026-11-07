using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.WorldObjects;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Serialization;

namespace Sprint2.Arena.Spawning
{
    [ExecuteAlways]
    public sealed class SpawnPointAuthoring : MonoBehaviour
    {
        public WorldObjectType Type = WorldObjectType.StationaryPoi;
        [FormerlySerializedAs("Owner")] public AffiliationColor Color = AffiliationColor.Neutral;
        [Range(0, 1)] public float Probability = 1;
        public SpawnPrefabPool Pool;
        public int ObjectId;

        private void Update() => ArenaPlacement.SnapInScene(transform, ArenaPlacement.Side(Type));

        private sealed class SpawnPointBaker : Baker<SpawnPointAuthoring>
        {
            public override void Bake(SpawnPointAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent(entity, new SpawnPoint
                {
                    Type = authoring.Type,
                    Color = authoring.Color,
                    Probability = authoring.Probability,
                    ObjectId = authoring.ObjectId
                });
                if (authoring.Pool == null) return;

                DependsOn(authoring.Pool);
                var entries = AddBuffer<SpawnPoolEntry>(entity);
                foreach (var prefab in authoring.Pool.Prefabs)
                {
                    if (prefab == null) continue;
                    entries.Add(new SpawnPoolEntry
                    {
                        Type = GetComponent<WorldObjectAuthoring>(prefab).Type,
                        Prefab = GetEntity(prefab, TransformUsageFlags.Dynamic)
                    });
                }
            }
        }
    }
}

using Sprint2.WorldObjects;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Arena.Spawning
{
    public sealed class SpawnPoolAuthoring : MonoBehaviour
    {
        public SpawnPrefabPool Pool;
        public StartingSpawnSystemConfig Config;

        private sealed class SpawnPoolBaker : Baker<SpawnPoolAuthoring>
        {
            public override void Bake(SpawnPoolAuthoring authoring)
            {
                DependsOn(authoring.Pool);
                DependsOn(authoring.Config);
                var entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new StartingSpawnSettings
                {
                    SizeMultiplier = authoring.Config != null ? authoring.Config.SizeMultiplier : 1
                });

                var buffer = AddBuffer<SpawnPoolEntry>(entity);
                if (authoring.Pool == null) return;

                foreach (var prefab in authoring.Pool.Prefabs)
                {
                    if (prefab == null) continue;
                    var definition = GetComponent<WorldObjectAuthoring>(prefab);
                    buffer.Add(new SpawnPoolEntry
                    {
                        Type = definition.Type,
                        Building = definition.Building,
                        Prefab = GetEntity(prefab, TransformUsageFlags.Dynamic)
                    });
                }
            }
        }
    }
}

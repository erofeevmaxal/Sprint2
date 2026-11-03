using Sprint2.Affiliation;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Arena.Spawning
{
    [DisableAutoCreation]
    public partial class InitialWorldSpawnSystem : SystemBase
    {
        private Random random;

        protected override void OnCreate()
        {
            RequireForUpdate<SpawnPoolEntry>();
            RequireForUpdate<StartingSpawnSettings>();
            RequireForUpdate<SpawnPoint>();
            random = new Random((uint)System.Environment.TickCount | 1u);
        }

        protected override void OnUpdate()
        {
            var pool = SystemAPI.GetSingletonBuffer<SpawnPoolEntry>(true);
            float sizeMultiplier = SystemAPI.GetSingleton<StartingSpawnSettings>().SizeMultiplier;
            using var commands = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (point, pose, entity) in
                     SystemAPI.Query<RefRO<SpawnPoint>, RefRO<LocalTransform>>().WithEntityAccess())
            {
                if (point.ValueRO.SpawnedEntity != Entity.Null) continue;

                int count = 0;
                foreach (var entry in pool)
                    if (entry.Type == point.ValueRO.Type) count++;
                if (count == 0) continue;

                int choice = random.NextInt(count);
                Entity prefab = Entity.Null;
                foreach (var entry in pool)
                {
                    if (entry.Type != point.ValueRO.Type) continue;
                    if (choice-- != 0) continue;
                    prefab = entry.Prefab;
                    break;
                }

                var instance = commands.Instantiate(prefab);
                var transform = pose.ValueRO;
                transform.Rotation = SpawnOrientation.FaceCenter(transform.Position);
                transform.Scale *= EntityManager.GetComponentData<LocalTransform>(prefab).Scale * sizeMultiplier;
                commands.SetComponent(instance, transform);
                commands.SetComponent(instance, new ColorAffiliation { Color = point.ValueRO.Color });

                var completed = point.ValueRO;
                completed.SpawnedEntity = instance;
                commands.SetComponent(entity, completed);
            }

            commands.Playback(EntityManager);
        }
    }
}

using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Selection;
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
            var defaultPool = EntityManager.GetBuffer<SpawnPoolEntry>(SystemAPI.GetSingletonEntity<StartingSpawnSettings>(), true);
            float sizeMultiplier = SystemAPI.GetSingleton<StartingSpawnSettings>().SizeMultiplier;
            using var commands = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (point, pose, entity) in
                     SystemAPI.Query<RefRO<SpawnPoint>, RefRO<LocalTransform>>().WithEntityAccess())
            {
                if (point.ValueRO.Attempted) continue;

                var completed = point.ValueRO;
                completed.Attempted = true;
                commands.SetComponent(entity, completed);
                if (random.NextFloat() >= point.ValueRO.Probability) continue;

                var pool = EntityManager.HasBuffer<SpawnPoolEntry>(entity)
                    ? EntityManager.GetBuffer<SpawnPoolEntry>(entity, true) : defaultPool;

                int count = 0;
                foreach (var entry in pool)
                    if (Matches(entry, point.ValueRO)) count++;
                if (count == 0) continue;

                int choice = random.NextInt(count);
                Entity prefab = Entity.Null;
                foreach (var entry in pool)
                {
                    if (!Matches(entry, point.ValueRO)) continue;
                    if (choice-- != 0) continue;
                    prefab = entry.Prefab;
                    break;
                }

                var instance = commands.Instantiate(prefab);
                var transform = pose.ValueRO;
                var prefabTransform = EntityManager.GetComponentData<LocalTransform>(prefab);
                transform.Position = new float3(CellCoordinates.Snap(transform.Position.xy, ArenaPlacement.Side(completed.Type)), 0);
                transform.Rotation = EntityManager.GetComponentData<WorldObject>(prefab).HasDirection
                    ? SpawnOrientation.FaceCenter(transform.Position)
                    : prefabTransform.Rotation;
                transform.Scale = ArenaPlacement.IsBuilding(completed.Type)
                    ? 1 : transform.Scale * prefabTransform.Scale * sizeMultiplier;
                commands.SetComponent(instance, transform);
                commands.SetComponent(instance, new ColorAffiliation { Color = point.ValueRO.Color });
                commands.SetComponent(instance, new ObjectReferenceId { Value = point.ValueRO.ObjectId });

                completed.SpawnedEntity = instance;
                commands.SetComponent(entity, completed);
            }

            commands.Playback(EntityManager);
        }

        private static bool Matches(SpawnPoolEntry entry, SpawnPoint point)
        {
            if (entry.Type != point.Type) return false;
            if (point.Type != WorldObjectType.Building) return true;
            return point.Building == BuildingKind.None
                ? entry.Building != BuildingKind.Base
                : entry.Building == point.Building;
        }
    }
}

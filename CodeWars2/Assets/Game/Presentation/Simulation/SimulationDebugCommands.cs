#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Match;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Selection;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine.SceneManagement;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class SimulationDebugConsole
    {
        private readonly List<Entity> spawnedPainters = new List<Entity>();

        private string SpawnPainter(EntityManager manager, float x, float y)
        {
            using var settings = manager.CreateEntityQuery(typeof(StartingSpawnSettings));
            if (!settings.TryGetSingleton<StartingSpawnSettings>(out var spawnSettings))
                return "Арена загружается.";

            using var cells = manager.CreateEntityQuery(typeof(ArenaCell));
            using var coordinates = cells.ToComponentDataArray<ArenaCell>(Allocator.Temp);
            var target = CellCoordinates.FromPosition(new float2(x, y));
            bool onArena = false;
            foreach (var cell in coordinates)
            {
                if (!cell.Coordinate.Equals(target)) continue;
                onArena = true;
                break;
            }
            if (!onArena) return "Укажи координаты внутри арены.";

            using var pools = manager.CreateEntityQuery(typeof(SpawnPoolEntry));
            using var poolEntities = pools.ToEntityArray(Allocator.Temp);
            foreach (var poolEntity in poolEntities)
            {
                var pool = manager.GetBuffer<SpawnPoolEntry>(poolEntity, true);
                foreach (var entry in pool)
                {
                    if (entry.Type != WorldObjectType.MovablePoi) continue;

                    var pose = manager.GetComponentData<LocalTransform>(entry.Prefab);
                    pose.Position = new float3(x, y, pose.Position.z);
                    pose.Scale *= spawnSettings.SizeMultiplier;
                    var painter = manager.Instantiate(entry.Prefab);
                    manager.SetComponentData(painter, pose);
                    manager.SetComponentData(painter, new ColorAffiliation { Color = AffiliationColor.Neutral });
                    int id = 20000 + spawnedPainters.Count;
                    manager.SetComponentData(painter, new ObjectReferenceId { Value = id });
                    spawnedPainters.Add(painter);
                    return $"Кружок №{id} создан.";
                }
            }
            return "Префаб кружка ещё не загружен.";
        }

        private static string Finish(EntityManager manager)
        {
            using var match = manager.CreateEntityQuery(typeof(MatchState), typeof(RoundClock));
            if (!match.TryGetSingleton<MatchState>(out var state) || !state.Running)
                return "Сейчас нет запущенного раунда.";

            var entity = match.GetSingletonEntity();
            var clock = manager.GetComponentData<RoundClock>(entity);
            clock.Elapsed = clock.Duration;
            manager.SetComponentData(entity, clock);
            return "Раунд завершается.";
        }

        private string Restart(EntityManager manager)
        {
            using var points = manager.CreateEntityQuery(typeof(SpawnPoint));
            using var spawns = points.ToComponentDataArray<SpawnPoint>(Allocator.Temp);
            foreach (var point in spawns)
                if (manager.Exists(point.SpawnedEntity)) manager.DestroyEntity(point.SpawnedEntity);

            foreach (var painter in spawnedPainters)
                if (manager.Exists(painter)) manager.DestroyEntity(painter);

            SceneManager.LoadScene(gameObject.scene.buildIndex);
            return "Арена перезагружается.";
        }
    }
}
#endif

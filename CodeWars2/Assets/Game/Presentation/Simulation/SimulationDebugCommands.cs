#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Sprint2.Arena.Spawning;
using Sprint2.Match;
using Unity.Collections;
using Unity.Entities;
using UnityEngine.SceneManagement;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class SimulationDebugConsole
    {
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

            SceneManager.LoadScene(gameObject.scene.buildIndex);
            return "Арена перезагружается.";
        }
    }
}
#endif

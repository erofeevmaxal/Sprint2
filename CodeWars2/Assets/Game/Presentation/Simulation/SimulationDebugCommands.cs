#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Sprint2.Match;
using Unity.Entities;
using UnityEngine.SceneManagement;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class SimulationDebugConsole
    {
        private static string NextCoding(EntityManager manager)
        {
            if (SoloSession.ControlsBothTeams) return "В песочнице нет Coding Time.";
            if (Multiplayer.LanSession.Client)
                return "Переход доступен только хосту.";

            using var match = manager.CreateEntityQuery(typeof(MatchState), typeof(RoundClock), typeof(CodingWindow));
            if (!match.TryGetSingleton<MatchState>(out var state) || !state.Running)
                return "Сейчас нет запущенного раунда.";

            var entity = match.GetSingletonEntity();
            var clock = manager.GetComponentData<RoundClock>(entity);
            var windows = manager.GetBuffer<CodingWindow>(entity, true);
            int next = clock.Coding.Next;
            if (next >= windows.Length || windows[next].At >= clock.Duration || clock.Elapsed >= clock.Duration)
                return "В этом раунде больше нет Coding Time.";

            clock.Coding.Window = default;
            clock.Elapsed = System.Math.Max(clock.Elapsed, windows[next].At);
            clock.Remaining = (float)(clock.Duration - clock.Elapsed);
            manager.SetComponentData(entity, clock);
            return $"Переход к Coding Time №{next + 1}.";
        }

        private static string SkipCoding(EntityManager manager)
        {
            if (Multiplayer.LanSession.Client) return "Пропуск доступен только хосту.";

            using var match = manager.CreateEntityQuery(typeof(MatchState), typeof(RoundClock));
            if (!match.TryGetSingleton<MatchState>(out var state) || !state.Running)
                return "Сейчас нет запущенного раунда.";

            var entity = match.GetSingletonEntity();
            var clock = manager.GetComponentData<RoundClock>(entity);
            if (!clock.Coding.Active) return "Сейчас нет Coding Time.";

            clock.Coding.Window = default;
            manager.SetComponentData(entity, clock);
            return "Coding Time пропущен.";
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

        private string Restart()
        {
            SceneManager.LoadScene(gameObject.scene.buildIndex);
            return "Арена перезагружается.";
        }
    }
}
#endif

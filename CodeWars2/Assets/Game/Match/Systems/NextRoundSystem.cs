using Sprint2.Robots;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class NextRoundSystem : SystemBase
    {
        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<RoundRoster>();
        }

        protected override void OnUpdate()
        {
            var state = SystemAPI.GetSingleton<MatchState>();
            if (!state.Finished || !SystemAPI.GetSingleton<RoundResult>().Counted
                || (!state.NextRoundRequested && !state.SurrenderRequested) || SystemAPI.HasSingleton<PracticeRound>()) return;

            using var robots = EntityManager.CreateEntityQuery(typeof(RobotIdentity));
            EntityManager.DestroyEntity(robots);
            using var projectiles = EntityManager.CreateEntityQuery(typeof(PaintProjectile));
            EntityManager.DestroyEntity(projectiles);

            var deployment = SystemAPI.GetSingletonBuffer<PlayerDeployment>();
            float initial = SystemAPI.GetSingleton<RoundRoster>().InitialElixir;
            for (int player = 0; player < deployment.Length; player++)
                deployment[player] = new PlayerDeployment { Elixir = initial };

            state.RoundNumber++;
            state.RobotsPerPlayer = 0;
            state.BlueBaseDestroyed = state.RedBaseDestroyed = false;
            state.Finished = state.Running = state.SurrenderRequested = state.NextRoundRequested = false;
            SystemAPI.SetSingleton(state);

            var clock = SystemAPI.GetSingleton<RoundClock>();
            clock.Elapsed = 0;
            clock.Coding = new CodingPhase { Paused = clock.Coding.Paused };
            clock.Remaining = clock.Duration;
            SystemAPI.SetSingleton(clock);
            SystemAPI.SetSingleton(new RoundResult());
            SystemAPI.GetSingletonBuffer<ScoredCell>().Clear();
            if (SystemAPI.TryGetSingletonBuffer<PaintBurst>(out var bursts)) bursts.Clear();
        }
    }
}

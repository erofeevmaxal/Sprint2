using Unity.Entities;
using Unity.Core;
using Sprint2.Match;

namespace Sprint2.Composition
{
    [DisableAutoCreation]
    public partial class RobotSimulationGroup : ComponentSystemGroup
    {
        public RobotSimulationGroup() => EnableSystemSorting = false;

        internal double PausedSeconds;
        private bool stepping;

        internal static double Now(World world)
        {
            var group = world.GetExistingSystemManaged<RobotSimulationGroup>();
            return world.Time.ElapsedTime - (group == null || group.stepping ? 0 : group.PausedSeconds);
        }

        protected override void OnUpdate()
        {
            var time = World.Time;
            if (!Training.TrainingSession.Active && SystemAPI.TryGetSingleton<MatchState>(out var state) &&
                state.Running && SystemAPI.TryGetSingletonBuffer<CodingWindow>(out var windows, true))
            {
                var clock = SystemAPI.GetSingletonRW<RoundClock>();
                double elapsed = clock.ValueRO.Elapsed;
                if (clock.ValueRW.Coding.Tick(elapsed, time.DeltaTime, windows))
                {
                    PausedSeconds = clock.ValueRO.Coding.Paused;
                    return;
                }
            }

            // All absolute gameplay deadlines use the same timeline, including physics and weapons.
            if (PausedSeconds == 0) { base.OnUpdate(); return; }
            World.PushTime(new TimeData(time.ElapsedTime - PausedSeconds, time.DeltaTime));
            stepping = true;
            try { base.OnUpdate(); }
            finally
            {
                stepping = false;
                World.PopTime();
            }
        }
    }
}

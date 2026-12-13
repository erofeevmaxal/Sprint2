using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Sprint2.Robots;

namespace Sprint2.Match
{
    [DisableAutoCreation]
    public partial class RoundClockSystem : SystemBase
    {
        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<RoundClock>();
        }

        protected override void OnUpdate()
        {
            var match = SystemAPI.GetSingletonRW<MatchState>();
            if (!match.ValueRO.Running) return;
            if (SystemAPI.TryGetSingleton<TrainingArena>(out var arena) && !arena.TimedAttempt) return;

            if (SystemAPI.TryGetSingleton<PracticeRound>(out var practice) && !practice.Started) return;

            var clock = SystemAPI.GetSingletonRW<RoundClock>();
            clock.ValueRW.Elapsed += SystemAPI.Time.DeltaTime;
            clock.ValueRW.Remaining = (float)math.max(0, clock.ValueRO.Duration - clock.ValueRO.Elapsed);
            if (clock.ValueRO.Remaining > 0.00001f && !match.ValueRO.SurrenderRequested) return;

            clock.ValueRW.Remaining = 0;
            match.ValueRW.Running = false;
            match.ValueRW.Finished = true;

            foreach (var velocity in SystemAPI.Query<RefRW<PhysicsVelocity>>().WithAll<RobotIdentity>())
                velocity.ValueRW = new PhysicsVelocity();
        }
    }
}

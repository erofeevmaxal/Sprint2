using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Match
{
    internal struct TrainingBaseShield : IComponentData { }

    // Lives on the streamed match entity, so checkpoints disappear with the round.
    public struct TrainingArena : IComponentData
    {
        public static readonly int2 ShooterCell = new(-6, 0);
        public static readonly int2 PusherCell = new(-2, 0);
        public static readonly int2 SafeCell = new(-2, 0);
        internal static readonly float2 WallStart = new(1.5f, 0.5f);
        internal const int FirstRedColumn = 3;

        public static readonly float2 WaypointA = new(-0.5f, 0.5f);
        public static readonly float2 WaypointB = new(4.5f, 3.5f);
        internal static bool InScoutField(int2 cell) =>
            cell.x >= -3 && cell.x <= 5 && cell.y >= -3 && cell.y <= 3;
        internal static bool IsScoutStation(int2 cell) =>
            cell.Equals(new int2(-2, -2)) || cell.Equals(new int2(2, 2));
        public Entity Shooter, Pusher, Wall, Enemy, Base, Ally, Reinforcement;
        public int CourseChapter, CourseExercise, Attempt, StageProgress, StageTarget;
        public bool CourseProgramQualified, ExerciseComplete, ExerciseFailed, HasDestination;
        public bool TimedAttempt, PriorityExampleRunning, PriorityMistakeSeen;
        public bool WaitingForContact;
        internal bool ContactRequested;
        internal uint SignalBaseline;
        public float SecondsLeft, RoleMeasure;
        public int2 RoleImpact;
        public float2 Destination;
        public bool Ready, WallCharged, HazardHit, Recovered, EnemyDestroyed;
        public int PaintedCells;
        public bool WallPainted;
    }
}

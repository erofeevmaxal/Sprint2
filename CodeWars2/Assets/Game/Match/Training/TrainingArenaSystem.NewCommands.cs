using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using Sprint2.WorldObjects.Combat;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Match
{
    public partial class TrainingArenaSystem
    {
        private const float ObstacleX = -2.35f;

        private void SetupCommandLesson(ref TrainingArena arena, Entity match, CourseTask task)
        {
            arena.StageTarget = 2;
            if (task == CourseTask.Turn)
            {
                arena.Enemy = SpawnPracticeRobot(match, 1, new float2(1.5f, 0.5f));
                return;
            }
            if (task == CourseTask.Direct)
            {
                PositionWall(arena.Wall);
                var pose = EntityManager.GetComponentData<LocalTransform>(arena.Wall);
                pose.Position.x = ObstacleX;
                EntityManager.SetComponentData(arena.Wall, pose);
                return;
            }

            var reserve = TrainingArena.WaypointA - new float2(0, 5);
            if (task == CourseTask.Reinforcement)
            {
                arena.StageTarget = 4;
                arena.Ally = SpawnPracticeRobot(match, 0, TrainingArena.WaypointA, heading: 180);
                var defender = EntityManager.GetComponentData<CombatHealth>(arena.Ally);
                defender.Current = 1;
                EntityManager.SetComponentData(arena.Ally, defender);
                arena.Enemy = SpawnPracticeRobot(match, 1, TrainingArena.WaypointA + new float2(0, 5), RobotRoles.Healer, 0);
                arena.Reinforcement = SpawnPracticeRobot(match, 0, reserve, heading: 180, slot: 101);
            }
            else arena.Ally = SpawnPracticeRobot(match, 0, reserve, heading: 180);

            // The partner only starts on assignment. No signal is sent while the player edits.
            if (arena.Shooter == Entity.Null) return;
            World.GetExistingSystemManaged<ProgramExecutorSystem>().SetSignal(0, SignalColor.Green, false);
            var sender = task == CourseTask.Signal ? arena.Ally : arena.Shooter;
            arena.SignalBaseline = EntityManager.GetComponentObject<ProgramExecution>(sender).SignalSequence;
            var partner = task == CourseTask.Reinforcement ? arena.Reinforcement : arena.Ally;
            AssignSignalPartner(partner, task == CourseTask.Signal);
        }

        private void AssignSignalPartner(Entity robot, bool sending)
        {
            var book = new RuleBook();
            var partner = book.Add();
            if (sending)
            {
                var point = book.Place(TrainingArena.WaypointA);
                partner.Lines.Add(new RuleLine
                {
                    Test = new RuleBlock(BlockKind.Always),
                    Actions = { new RuleBlock(BlockKind.SendSignal)
                    {
                        Signal = SignalColor.Green, Mode = SignalMode.On, Target = RuleTarget.Point, Point = point.Id
                    } }
                });
            }
            else
            {
                partner.Lines.Add(new RuleLine
                {
                    Test = new RuleBlock(BlockKind.Signal) { Signal = SignalColor.Green, Mode = SignalMode.On },
                    Actions = { new RuleBlock(BlockKind.Move) { Target = RuleTarget.Signal, Amount = 0 } }
                });
            }
            EntityManager.GetComponentObject<ProgramExecution>(robot).SetProgram(RuleCompiler.Compile(partner, book));
        }

        private bool UpdateCommandLesson(ref TrainingArena arena, CourseTask task)
        {
            if (task == CourseTask.Turn)
            {
                var pose = EntityManager.GetComponentData<LocalTransform>(arena.Shooter);
                if (math.rotate(pose.Rotation, new float3(0, -1, 0)).x > 0.99f) arena.StageProgress = 1;
                if (arena.StageProgress == 0) return false;
                if (!EntityManager.HasComponent<CombatHealth>(arena.Enemy)) return true;
                var health = EntityManager.GetComponentData<CombatHealth>(arena.Enemy);
                return health.Current < health.Maximum;
            }
            if (task == CourseTask.Direct)
            {
                float displacement = PositionOf(arena.Wall).x - ObstacleX;
                if (displacement > 0.04f) arena.StageProgress = 1;
                return displacement >= 0.4f;
            }

            if (task == CourseTask.Reinforcement)
            {
                if (arena.ContactRequested)
                    World.GetExistingSystemManaged<ProgramExecutorSystem>().SetSignal(0, SignalColor.Green, false);
                if (AwaitTrialShot(ref arena) || EntityManager.Exists(arena.Ally)) return false;
                if (arena.StageProgress == 1) arena.StageProgress = 2;
            }

            var sender = task == CourseTask.Signal ? arena.Ally : arena.Shooter;
            var receiver = task switch
            {
                CourseTask.Signal => arena.Shooter,
                CourseTask.Reinforcement => arena.Reinforcement,
                _ => arena.Ally
            };
            if (!EntityManager.Exists(sender) || !EntityManager.Exists(receiver)) return false;
            var sent = EntityManager.GetComponentObject<ProgramExecution>(sender);
            var received = EntityManager.GetComponentObject<ProgramExecution>(receiver).Received;
            if (sent.SignalSequence != arena.SignalBaseline && sent.SentColor == SignalColor.Green && !sent.SentOff &&
                received.Data == RuleTarget.SignalPosition && Near(received.Position, TrainingArena.WaypointA, CourseRules.MarkerTolerance))
            {
                arena.StageProgress = arena.StageTarget - 1;
                arena.HasDestination = true;
                arena.Destination = received.Position;
            }
            return arena.StageProgress == arena.StageTarget - 1 && Near(PositionOf(receiver), arena.Destination, 0.4f);
        }
    }
}

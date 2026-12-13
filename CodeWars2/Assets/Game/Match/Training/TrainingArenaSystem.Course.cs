using Sprint2.Arena.Cells;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.Robots.Shooting;
using Sprint2.Training;
using Sprint2.WorldObjects.Combat;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Match
{
    public partial class TrainingArenaSystem
    {
        private void UpdateCourse(Entity match, ref TrainingArena arena)
        {
            if (TrainingSession.Chapter != arena.CourseChapter || TrainingSession.Exercise != arena.CourseExercise)
                SetUpExercise(match, ref arena);
            if (arena.Attempt == 0 || arena.ExerciseComplete || arena.ExerciseFailed || !EntityManager.Exists(arena.Shooter)) return;
            var execution = EntityManager.GetComponentObject<ProgramExecution>(arena.Shooter);
            if (execution.Program == null) return;
            var task = TrainingCourse.Get(arena.CourseChapter, arena.CourseExercise).Task;
            var proof = EntityManager.GetComponentData<CourseObservation>(match);
            float2 pose = PositionOf(arena.Shooter);
            if (EntityManager.IsComponentEnabled<NavigateIntent>(arena.Shooter))
            {
                var intent = EntityManager.GetComponentData<NavigateIntent>(arena.Shooter);
                arena.HasDestination = intent.FixedPoint || EntityManager.HasComponent<LocalTransform>(intent.Target);
                arena.Destination = intent.FixedPoint ? intent.Point : arena.HasDestination ? PositionOf(intent.Target) : pose;
            }

            bool success = false;
            switch (task)
            {
                case CourseTask.Waypoint:
                    success = arena.HasDestination && Near(arena.Destination, TrainingArena.WaypointA, 1) &&
                        Near(pose, arena.Destination, 0.28f);
                    break;
                case CourseTask.Patrol:
                case CourseTask.PatrolDefense:
                    success = CheckRoute(match, ref arena, ref proof, task, execution, pose);
                    break;
                case CourseTask.RangeGate:
                    success = ObserveRangeGate(ref arena, ref proof, execution);
                    break;
                case CourseTask.ReserveShot:
                    success = ObserveReserveShot(ref arena, ref proof);
                    break;
                case CourseTask.FiringPosition:
                    success = ObserveFiringPosition(ref arena, ref proof, pose);
                    break;
                case CourseTask.Guard:
                    if (arena.PriorityExampleRunning)
                    {
                        ObserveMissedPost(ref arena, ref proof, pose);
                        break;
                    }
                    success = Near(pose, TrainingArena.WaypointA, 1.05f) && ActiveAction(execution, BlockKind.Stop) &&
                        math.lengthsq(EntityManager.GetComponentData<PhysicsVelocity>(arena.Shooter).Linear) < 0.01f;
                    break;
                case CourseTask.Escort:
                    if (AwaitContact(match, ref arena, ref proof, task, execution)) break;
                    success = math.abs(math.distance(pose, PositionOf(arena.Ally)) - 2) < 0.25f &&
                        !Near(pose, CellCoordinates.Center(TrainingArena.ShooterCell), 1);
                    break;
                case CourseTask.Retreat:
                    if (AwaitContact(match, ref arena, ref proof, task, execution)) break;
                    success = math.distance(pose, PositionOf(arena.Enemy)) >= 4.85f;
                    break;
                case CourseTask.Ram:
                    arena.RoleMeasure = math.distance(PositionOf(arena.Enemy), proof.EnemyOrigin);
                    success = arena.RoleMeasure >= 1.2f;
                    break;
                case CourseTask.ScoutHome:
                case CourseTask.ScoutEnemy:
                case CourseTask.ScoutAll:
                    success = CheckScout(ref proof, execution, ref arena, task, pose);
                    break;
                case CourseTask.TankShield:
                    success = CheckTank(ref arena, ref proof, pose);
                    break;
                case CourseTask.HeavySplash:
                case CourseTask.SprayFan:
                    var weapon = EntityManager.GetComponentData<CourseWeaponTrial>(arena.Shooter);
                    int painted = task == CourseTask.SprayFan ? weapon.WidestVolley : weapon.LargestSplash;
                    arena.StageProgress = math.min(arena.StageTarget, painted);
                    arena.RoleMeasure = painted;
                    arena.RoleImpact = weapon.ImpactCell;
                    success = arena.StageProgress == arena.StageTarget;
                    break;
                case CourseTask.TerritoryClock:
                    arena.SecondsLeft = EntityManager.GetComponentData<RoundClock>(match).Remaining;
                    var result = EntityManager.GetComponentData<RoundResult>(match);
                    if (result.Counted)
                    {
                        success = result.Winner > 0 && !result.RedBaseDestroyed && ClockLanePainted();
                        arena.ExerciseFailed = !(arena.CourseProgramQualified && success);
                    }
                    break;
            }
            if (success && arena.CourseProgramQualified)
            {
                arena.StageProgress = arena.StageTarget;
                arena.ExerciseComplete = true;
                StopRobot(arena.Shooter);
            }
            EntityManager.SetComponentData(match, proof);
        }

        private void ObserveMissedPost(ref TrainingArena arena, ref CourseObservation proof, float2 pose)
        {
            if (arena.PriorityMistakeSeen) return;
            // Wait for a full B → A circuit before observing which row the robot picks next.
            if (proof.RouteStep == 0 && Near(pose, TrainingArena.WaypointB, 0.5f)) proof.RouteStep = 1;
            if (proof.RouteStep == 1 && Near(pose, TrainingArena.WaypointA, 0.5f)) proof.RouteStep = 2;
            if (proof.RouteStep != 2 || !arena.HasDestination || !Near(arena.Destination, TrainingArena.WaypointB, 1f) ||
                Near(pose, TrainingArena.WaypointA, 1.5f)) return;
            arena.PriorityMistakeSeen = true;
            StopRobot(arena.Shooter);
        }

        private bool CheckRoute(Entity match, ref TrainingArena arena, ref CourseObservation proof, CourseTask task,
            ProgramExecution execution, float2 pose)
        {
            if (proof.RouteStep == 0 && Near(pose, TrainingArena.WaypointA, 0.35f)) proof.RouteStep = 1;
            if (proof.RouteStep == 1 && Near(pose, TrainingArena.WaypointB, 0.35f))
            {
                proof.RouteStep = 2;
                if (task == CourseTask.PatrolDefense)
                {
                    arena.Enemy = SpawnPracticeRobot(match, 1, pose + new float2(4, 0));
                    EntityManager.SetComponentData(arena.Enemy, CombatHealth.Full(30));
                }
            }
            arena.StageProgress = proof.RouteStep;
            if (proof.RouteStep != 2) return false;
            if (task == CourseTask.PatrolDefense) return arena.Enemy != Entity.Null && !EntityManager.Exists(arena.Enemy);
            if (!Near(pose, TrainingArena.WaypointB, 0.4f)) { proof.RestStarted = -1; return false; }
            if (!double.IsNaN(execution.ResumeAt)) proof.RestStarted = execution.ResumeAt;
            return proof.RestStarted >= 0 && SystemAPI.Time.ElapsedTime >= proof.RestStarted;
        }

        private bool CheckScout(ref CourseObservation proof, ProgramExecution execution, ref TrainingArena arena,
            CourseTask task, float2 pose)
        {
            if (proof.HasScoutGoal && Near(pose, proof.ScoutGoal, 0.4f))
            {
                if (task != CourseTask.ScoutAll) return true;
                proof.ScoutedSides |= proof.ScoutGoal.x < 0 ? 1 : 2;
                arena.StageProgress = math.countbits(proof.ScoutedSides);
                if (arena.StageProgress == 2) return true;
            }
            if (!arena.HasDestination || execution.ExploreIndex == 0) return false;
            int2 cell = CellCoordinates.FromPosition(arena.Destination);
            if (!TrainingArena.InScoutField(cell) || task == CourseTask.ScoutEnemy && cell.x < 0 ||
                task == CourseTask.ScoutHome && cell.x >= 0) return false;
            proof.ScoutGoal = arena.Destination;
            proof.HasScoutGoal = true;
            return false;
        }

        private static bool ActiveAction(ProgramExecution execution, BlockKind kind)
        {
            var commands = execution.Program.InitialState.Body.Commands;
            if (commands.Count == 0 || commands[0] is not ChooseLine choose) return false;
            foreach (var (_, body) in choose.Lines)
            foreach (var command in body.Commands)
                if (command.SourceBlockId == execution.SourceBlockId && command is RuleAction action)
                    return action.Block.Kind == kind;
            return false;
        }

        private float2 PositionOf(Entity entity) => EntityManager.GetComponentData<LocalTransform>(entity).Position.xy;
        private static bool Near(float2 point, float2 target, float radius) => math.distancesq(point, target) <= radius * radius;
    }
}

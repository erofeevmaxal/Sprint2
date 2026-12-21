using Sprint2.Match;
using Sprint2.Training;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private EntityQuery programTargets;
        private Entity programTarget;
        private int targetCard = -1;
        private int assignedCard = -1;
        private bool carrying;
        private Vector2 lastPointer;
        private float pickupTime;
        private float tilt;

        private Entity assignedRobot;
        private RobotProgram assignedProgram;
        private string assignedName;
        private float appliedAt;
        private float droppedAt;

        private void UpdateProgramDrag(Rect arena, Rect hand, Camera camera, int player)
        {
            if (!carrying)
            {
                carrying = true;
                pickupTime = Time.unscaledTime;
                lastPointer = pointer;
                tilt = 0;
            }

            var previous = programTarget;
            programTarget = Entity.Null;
            var screen = new Vector2(pointer.x, Screen.height - pointer.y);
            bool canAssign = (!TrainingSession.Active || !TrainingHud.Covers(screen)) &&
                (!TrainingSession.Guided || (TrainingProgramAllowed(draggingProgram) &&
                    (TrainingSession.Stage != TrainingStage.Rescue || lessonArena.HazardHit)));
            if (canAssign && arena.Contains(pointer) && !hand.Contains(pointer) && !Editor.Covers(screen))
            {
                float closest = float.PositiveInfinity;
                using var robots = programTargets.ToEntityArray(Allocator.Temp);
                foreach (var robot in robots)
                {
                    if (!CanControl(player, world.EntityManager.GetComponentData<ProgramExecutor>(robot).Player)) continue;
                    if (TrainingSession.Guided && !TrainingAssignmentTarget(robot)) continue;
                    var center = RobotCenter(robot, arena, camera);
                    float bodyRadius = world.EntityManager.GetComponentData<Sprint2.Robots.RobotMotion>(robot).Radius;
                    float radius = Mathf.Max(26, arena.height * bodyRadius * 0.5f / camera.orthographicSize);
                    if (ProgramBadge(HealthPoint(center, arena, camera, bodyRadius)).Contains(pointer))
                    {
                        programTarget = robot;
                        break;
                    }

                    float distance = Vector2.Distance(pointer, center);
                    if (distance >= closest || distance > radius + (robot == previous ? 8 : 0)) continue;
                    closest = distance;
                    programTarget = robot;
                }
            }

            float velocity = (pointer.x - lastPointer.x) / Mathf.Max(0.001f, Time.unscaledDeltaTime);
            float slope = programTarget == Entity.Null && targetCard < 0 ? Mathf.Clamp(velocity * 0.008f - 3, -10, 10) : 0;
            tilt = Mathf.Lerp(tilt, slope, 1 - Mathf.Exp(-15 * Time.unscaledDeltaTime));
            lastPointer = pointer;
        }

        private Vector2 RobotCenter(Entity robot, Rect arena, Camera camera)
        {
            var position = world.EntityManager.GetComponentData<LocalTransform>(robot).Position;
            var uv = camera.WorldToViewportPoint(position);
            return new Vector2(arena.xMin + uv.x * arena.width, arena.yMax - uv.y * arena.height);
        }

        private void DropProgram(int player)
        {
            if (TrainingSession.Guided && !TrainingProgramAllowed(draggingProgram))
            {
                if (TrainingSession.Advanced)
                {
                    if (TrainingHud.NeedsPrediction(draggingProgram))
                    {
                        Editor.ReopenCourseDraft(draggingProgram);
                        Editor.Notify("Сначала выбери прогноз в карточке задания.");
                        return;
                    }
                    // Snapshot explains the actual missing condition, action or waypoint.
                    if (draggingProgram >= 0 && draggingProgram < Editor.ProgramCount) Editor.Snapshot(draggingProgram);
                    return;
                }
                int expected = TrainingSession.Stage == TrainingStage.Rescue ? 1 : 0;
                Editor.Notify(draggingProgram != expected
                    ? $"На этом шаге нужна вкладка «{expected + 1}»."
                    : "Сначала заверши правило в редакторе.");
                return;
            }
            if (TrainingSession.Guided && TrainingSession.Stage == TrainingStage.Rescue && !lessonArena.HazardHit)
            {
                Editor.Notify("Посмотри на здоровье робота на красной краске.");
                return;
            }
            if (programTarget == Entity.Null && targetCard < 0)
            {
                if (TrainingSession.Practice) TrainingHud.ReportPracticeInput("Отпусти номер программы над своим роботом.");
                else if (TrainingSession.Guided) Editor.Notify("Отпусти номер программы над отмеченным своим роботом.");
                else Editor.Notify("Программа не назначена.");
                sounds?.RejectProgram();
                return;
            }
            var snapshot = Editor.Snapshot(draggingProgram);
            if (snapshot == null)
            {
                sounds?.RejectProgram();
                return;
            }

            bool courseQualified = TrainingSession.Advanced && Editor.MeetsCourseGoal(draggingProgram);
            if (TrainingSession.Practice) TrainingHud.ReportPracticeInput(null);
            if (targetCard >= 0)
                Editor.SetCardProgram(targetCard, draggingProgram);
            else
            {
                if (TrainingSession.Advanced && TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise).Task == CourseTask.Retreat)
                    TrainingSession.RememberRetreat(courseQualified ? Editor.PortableTactic(draggingProgram) : null);
                if (SoloSession.ControlsBothTeams)
                    player = world.EntityManager.GetComponentData<ProgramExecutor>(programTarget).Player;
                if (Multiplayer.LanSession.Client)
                    Editor.SendOrder(new Multiplayer.PlayerOrder
                    {
                        Action = Multiplayer.ActionType.Assign, Slot = draggingProgram,
                        Index = world.EntityManager.GetComponentData<Sprint2.Robots.RobotIdentity>(programTarget).Slot
                    });
                else world.GetExistingSystemManaged<DeploymentSystem>().Assign(player, programTarget, draggingProgram, snapshot, courseQualified);
            }
            if (TrainingSession.Practice) Editor.ClosePracticePlan();
            if (TrainingSession.Advanced) Editor.FollowCourseAssignment(draggingProgram);
            assignedRobot = programTarget;
            assignedCard = targetCard;
            assignedSlot = draggingProgram;
            assignedProgram = snapshot;
            assignedName = Editor.ProgramName(draggingProgram);
            appliedAt = -1;
            droppedAt = Time.unscaledTime;
            if (assignedCard >= 0) ConfirmAssignment();
        }

        private void ConfirmAssignment()
        {
            Editor.ProgramAttached(assignedSlot);
            appliedAt = Time.unscaledTime;
            sounds?.AssignProgram();
        }

        private void CheckAssignment()
        {
            if (assignedProgram == null) return;
            var manager = world.EntityManager;
            if (Time.unscaledTime - (appliedAt < 0 ? droppedAt : appliedAt) > 1.2f ||
                assignedCard < 0 && !manager.Exists(assignedRobot))
            {
                assignedProgram = null;
                return;
            }
            if (assignedCard >= 0) return;
            var execution = manager.GetComponentObject<ProgramExecution>(assignedRobot);
            if (execution.Program == assignedProgram && !double.IsNegativeInfinity(execution.LostAt))
            {
                assignedProgram = null;
                return;
            }
            if (appliedAt < 0 && (execution.Program == assignedProgram ||
                Multiplayer.LanSession.Client && manager.GetComponentData<ProgramExecutor>(assignedRobot).ProgramSlot == assignedSlot))
            {
                ConfirmAssignment();
                if (TrainingSession.Active)
                {
                    LastTrainingAssigned = assignedRobot;
                    if (TrainingSession.Stage == TrainingStage.DefeatRobot && assignedRobot == lessonArena.Shooter)
                        TrainingPriorityAssigned = true;
                }
            }
        }
    }
}

using Sprint2.Match;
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
            if (arena.Contains(pointer) && !hand.Contains(pointer) &&
                !Editor.Covers(new Vector2(pointer.x, Screen.height - pointer.y)))
            {
                float radius = Mathf.Max(26, arena.height * 0.55f / camera.orthographicSize);
                float closest = float.PositiveInfinity;
                using var robots = programTargets.ToEntityArray(Allocator.Temp);
                foreach (var robot in robots)
                {
                    if (world.EntityManager.GetComponentData<ProgramExecutor>(robot).Player != player) continue;
                    var center = RobotCenter(robot, arena, camera);
                    if (ProgramBadge(HealthPoint(center, arena, camera)).Contains(pointer))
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
            float slope = programTarget == Entity.Null ? Mathf.Clamp(velocity * 0.008f - 3, -10, 10) : 0;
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
            if (programTarget == Entity.Null)
            {
                Editor.Notify("Программа не назначена.");
                sounds?.RejectProgram();
                return;
            }
            var snapshot = Editor.Snapshot(draggingProgram);
            if (snapshot == null)
            {
                sounds?.RejectProgram();
                return;
            }

            world.GetExistingSystemManaged<DeploymentSystem>().Assign(player, programTarget, draggingProgram, snapshot);
            assignedRobot = programTarget;
            assignedProgram = snapshot;
            assignedName = Editor.ProgramName(draggingProgram);
            appliedAt = -1;
            droppedAt = Time.unscaledTime;
        }

        private void CheckAssignment()
        {
            if (assignedProgram == null) return;
            var manager = world.EntityManager;
            if (!manager.Exists(assignedRobot) || Time.unscaledTime - (appliedAt < 0 ? droppedAt : appliedAt) > 1.2f)
            {
                assignedProgram = null;
                return;
            }
            if (appliedAt < 0 && manager.GetComponentObject<ProgramExecution>(assignedRobot).Program == assignedProgram)
            {
                appliedAt = Time.unscaledTime;
                sounds?.AssignProgram();
            }
        }
    }
}

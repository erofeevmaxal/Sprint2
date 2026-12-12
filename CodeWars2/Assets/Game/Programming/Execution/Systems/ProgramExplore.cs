using Sprint2.Programming.Model.Commands;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Entities;
using Unity.Physics;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private Dispatch ExploreArea(ExploreCommand command, ProgramExecution execution,
            ObjectProgramContext context, Entity executor, Entity robot, double now)
        {
            if (!execution.Explorations.TryGetValue(command.SourceBlockId, out var movement))
            {
                var area = (Model.MapReference)context.Evaluate(command.Area);
                if (!context.AreaBounds(area, out var minimum, out var maximum))
                {
                    Result(execution, false, "Область не найдена");
                    return Dispatch.Yield;
                }
                movement = new ProgramMovement(EntityManager, minimum, maximum);
                execution.Explorations.Add(command.SourceBlockId, movement);
            }
            execution.Movement = movement;

            if (movement.BodyRunning)
            {
                movement.BodyRunning = false;
                movement.NextActionAt = now + Unity.Mathematics.math.max(0.05f,
                    ProgramExpressionEvaluator.Number(command.Interval, context));
            }
            if (double.IsNaN(movement.NextActionAt))
                movement.NextActionAt = now + Unity.Mathematics.math.max(0.05f,
                    ProgramExpressionEvaluator.Number(command.Interval, context));

            if (movement.Navigating && !execution.Waiting)
            {
                movement.Next++;
                movement.Navigating = false;
            }
            if (movement.Next >= movement.Points.Count)
            {
                execution.Explorations.Remove(command.SourceBlockId);
                execution.Movement = null;
                Result(execution, movement.Points.Count != 0, "Исследование области завершено");
                return Dispatch.Yield;
            }

            if (now >= movement.NextActionAt)
            {
                PauseExplore(execution, executor, robot);
                movement.Navigating = false;
                movement.BodyRunning = true;
                execution.Frames.Add(new ExecutionFrame(command.Body, 1, command.SourceBlockId));
                return Dispatch.Retry;
            }
            if (!execution.Waiting)
            {
                NavigatePoint(execution, executor, movement.Points[movement.Next], false);
                movement.Navigating = true;
            }
            return Dispatch.Retry;
        }

        private void PauseExplore(ProgramExecution execution, Entity executor, Entity robot)
        {
            execution.Waiting = false;
            execution.SetActivity(ExecutionActivity.Running);
            execution.Movement = null;
            EntityManager.SetComponentEnabled<NavigateIntent>(executor, false);
            EntityManager.SetComponentData(executor, new ActionProgress { Status = ActionStatus.Idle });
            EntityManager.SetComponentData(robot, new PhysicsVelocity());
        }

        private void BreakLoop(ProgramExecution execution, Entity executor, Entity robot)
        {
            for (int index = execution.Frames.Count - 1; index >= 0; index--)
            {
                var loop = execution.Frames[index];
                if (loop.LoopSource == null) continue;
                execution.Frames.RemoveRange(index, execution.Frames.Count - index);
                if (index > 0)
                {
                    var parent = execution.Frames[index - 1];
                    if (parent.Index < parent.Sequence.Commands.Count
                        && parent.Sequence.Commands[parent.Index] is WhileCommand)
                    {
                        parent.Index++;
                        execution.Frames[index - 1] = parent;
                    }
                }

                if (execution.Explorations.TryGetValue(loop.LoopSource, out var movement))
                {
                    movement.BodyRunning = false;
                    movement.NextActionAt = double.NaN;
                    PauseExplore(execution, executor, robot);
                    if (index > 0)
                    {
                        var parent = execution.Frames[index - 1];
                        parent.Index++;
                        execution.Frames[index - 1] = parent;
                    }
                }
                return;
            }
        }
    }
}

using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private Dispatch MovePoint(PointMovementCommand command, ProgramExecution execution,
            ObjectProgramContext context, Entity executor, Entity robot)
        {
            if (command.Predicate != null && !ProgramExpressionEvaluator.Boolean(command.Predicate, context))
            {
                StopMovement(execution, executor, robot);
                Result(execution, true, "Условие движения больше не выполняется");
                return Dispatch.Yield;
            }

            if (execution.Waiting) return Dispatch.Retry;

            if (command.Mode == PointMovement.Explore)
                return Explore(command, execution, context, executor);

            if (execution.Movement != null)
            {
                execution.Movement = null;
                return Dispatch.Yield;
            }

            var point = (PositionValue)context.Evaluate(command.Point);
            bool flee = command.Mode == PointMovement.Flee;
            NavigatePoint(execution, executor, new float2(point.X, point.Y), flee);
            if (flee) execution.Movement = new ProgramMovement();
            return flee ? Dispatch.Retry : Dispatch.Yield;
        }

        private Dispatch Explore(PointMovementCommand command, ProgramExecution execution, ObjectProgramContext context, Entity executor)
        {
            var movement = execution.Movement;
            if (movement == null)
            {
                var area = (MapReference)context.Evaluate(command.Area);
                if (!context.AreaBounds(area, out var min, out var max))
                {
                    Result(execution, false, "Область не найдена");
                    return Dispatch.Yield;
                }
                execution.Movement = movement = new ProgramMovement(EntityManager, min, max);
            }
            if (movement.Next > 0 && execution.LastActionSucceeded) movement.ReachedCell = true;
            if (movement.Next == movement.Points.Count)
            {
                if (!movement.ReachedCell)
                {
                    execution.Movement = null;
                    Result(execution, false, "В области нет доступных клеток");
                    return Dispatch.Yield;
                }

                movement.Next = 0;
                movement.ReachedCell = false;
            }

            NavigatePoint(execution, executor, movement.Points[movement.Next++], false);
            return Dispatch.Retry;
        }

        private void NavigatePoint(ProgramExecution execution, Entity executor, float2 point, bool away)
        {
            EntityManager.SetComponentData(executor, new NavigateIntent
            {
                Point = point,
                FixedPoint = true,
                Away = away,
                StopDistance = CellNavigationTarget.StopDistance,
                AvoidObstacles = !away
            });
            EntityManager.SetComponentEnabled<NavigateIntent>(executor, true);
            Request(execution, executor, ExecutionActivity.Navigating);
        }

        private void StopMovement(ProgramExecution execution, Entity executor, Entity robot)
        {
            execution.Movement = null;
            execution.SetActivity(ExecutionActivity.Running);
            if (!execution.Waiting) return;

            EntityManager.SetComponentEnabled<NavigateIntent>(executor, false);
            EntityManager.SetComponentData(executor, new ActionProgress { Status = ActionStatus.Completed });
            EntityManager.SetComponentData(robot, new PhysicsVelocity());
        }
    }
}

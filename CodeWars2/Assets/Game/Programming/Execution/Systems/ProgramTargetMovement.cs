using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private Dispatch MoveTarget(TargetMovementCommand command, ProgramExecution execution,
            ObjectProgramContext context, Entity executor, Entity robot, double now)
        {
            if (command.Push) return Push(command, execution, context, robot, now);

            var intent = new NavigateIntent
            {
                StopDistance = command.StopDistance == null ? CellNavigationTarget.StopDistance
                    : math.max(0, ProgramExpressionEvaluator.Number(command.StopDistance, context)),
                AvoidObstacles = command.Navigate
            };
            var target = context.Evaluate(command.Target);
            if (target is ObjectToken token)
            {
                intent.TouchTarget = command.StopDistance == null;
                intent.Target = context.Resolve(new ObjectExpression(command.SourceBlockId, ObjectQuery.Reference, token.Id));
                if (intent.Target == Entity.Null)
                {
                    Result(execution, false, "Объект не найден");
                    return Dispatch.Yield;
                }
            }
            else
            {
                intent.FixedPoint = true;
                intent.Point = context.TargetPosition(command.Target);
            }
            EntityManager.SetComponentData(executor, intent);
            EntityManager.SetComponentEnabled<NavigateIntent>(executor, true);
            Request(execution, executor, ExecutionActivity.Navigating);
            return Dispatch.Yield;
        }

        private Dispatch Push(TargetMovementCommand command, ProgramExecution execution,
            ObjectProgramContext context, Entity robot, double now)
        {
            var motion = EntityManager.GetComponentData<RobotMotion>(robot);
            if (double.IsNaN(execution.PushStarted))
            {
                var pose = EntityManager.GetComponentData<LocalTransform>(robot);
                execution.PushDirection = math.normalizesafe(context.TargetPosition(command.Target) - pose.Position.xy,
                    math.rotate(pose.Rotation, new float3(0, -1, 0)).xy);
                execution.PushStarted = now;
            }

            return PushForward(execution, robot, motion, now);
        }

        private Dispatch PushForward(ProgramExecution execution, Entity robot, RobotMotion motion, double now)
        {
            double elapsed = now - execution.PushStarted;
            float forwardTime = motion.PushDistance / motion.PushSpeed;
            float backTime = motion.PushRecoil / motion.Speed;
            execution.SetActivity(ExecutionActivity.Dashing, execution.PushStarted + forwardTime + backTime);
            if (elapsed >= forwardTime + backTime)
            {
                EntityManager.SetComponentData(robot, new PhysicsVelocity());
                execution.PushStarted = double.NaN;
                execution.SetActivity(ExecutionActivity.Running);
                Result(execution, true, "Толчок выполнен");
                return Dispatch.Yield;
            }

            float speed = elapsed < forwardTime ? motion.PushSpeed : -motion.Speed;
            EntityManager.SetComponentData(robot, new PhysicsVelocity
            {
                Linear = new float3(execution.PushDirection * speed, 0)
            });
            return Dispatch.Retry;
        }
    }
}

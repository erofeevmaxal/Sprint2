using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private Dispatch Shoot(ShootingCommand command, ProgramExecution execution,
            ObjectProgramContext context, Entity robot)
        {
            var weapon = EntityManager.GetComponentData<RobotWeapon>(robot);
            if (command.Action == ShootingAction.Stop)
            {
                weapon.Continuous = false;
                EntityManager.SetComponentData(robot, weapon);
                Result(execution, true, "Непрерывная стрельба выключена");
                return Dispatch.Yield;
            }

            if (execution.ShotQueued)
            {
                if (command.Action == ShootingAction.Start)
                {
                    if (weapon.Target != Entity.Null || weapon.AimAtPosition) return WaitForShot(execution);
                    execution.ShotQueued = false;
                    Result(execution, weapon.Continuous, weapon.Continuous
                        ? "Непрерывная стрельба вперёд включена" : "Стрельба отменена: цель недоступна");
                    return Dispatch.Yield;
                }

                if (weapon.ShotsFired != execution.ShotsBefore)
                {
                    execution.ShotQueued = false;
                    Result(execution, true, "Выстрел выполнен");
                    return Dispatch.Yield;
                }
                if (weapon.SingleRequested) return WaitForShot(execution);
                execution.ShotQueued = false;
                Result(execution, false, "Выстрел отменён: цель недоступна");
                return Dispatch.Yield;
            }

            weapon.Target = Entity.Null;
            weapon.AimAtPosition = false;
            if (command.Target != null)
            {
                var value = context.Evaluate(command.Target);
                if (value is ObjectToken token)
                {
                    weapon.Target = context.Resolve(new ObjectExpression(command.SourceBlockId, ObjectQuery.Reference, token.Id));
                    if (weapon.Target == Entity.Null)
                    {
                        Result(execution, false, "Цель не найдена");
                        return Dispatch.Yield;
                    }
                }
                else if (value is PositionValue point)
                {
                    weapon.Position = new float2(point.X, point.Y);
                    weapon.AimAtPosition = true;
                }
                else throw new ProgramEvaluationException(command.SourceBlockId, "Цель выстрела — объект или позиция.");
            }

            if (command.Action == ShootingAction.Start) weapon.Continuous = true;
            weapon.SingleRequested = command.Action == ShootingAction.Shoot;
            EntityManager.SetComponentData(robot, weapon);
            if (!weapon.SingleRequested)
            {
                if (weapon.Target != Entity.Null || weapon.AimAtPosition)
                {
                    execution.ShotQueued = true;
                    return WaitForShot(execution);
                }

                Result(execution, true, "Непрерывная стрельба включена");
                return Dispatch.Yield;
            }

            execution.ShotQueued = true;
            execution.ShotsBefore = weapon.ShotsFired;
            return WaitForShot(execution);
        }

        private static Dispatch WaitForShot(ProgramExecution execution)
        {
            execution.SetActivity(ExecutionActivity.WaitingShot);
            return Dispatch.Retry;
        }
    }
}

using System;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model.Commands;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Presentation.Simulation.Inspection
{
    public sealed partial class RobotInspectorReader
    {
        private static string ReadStatus(EntityManager manager, Entity robot, ProgramExecution execution,
            double now, bool hasAttack, RobotAttack attack)
        {
            string status;
            if (execution.Program == null)
                status = "Ждёт программу. Перетащите программу из списка на этого робота.";
            else if (execution.Warning != null)
                status = "Ошибка программы: " + ShortText(execution.Warning, 280);
            else
                status = ReadActivity(manager, robot, execution, now);

            if (hasAttack)
                status += $"\nСтамина: {Number(attack.Stamina)} / {Number(attack.MaxStamina)}; на атаку нужно {Number(attack.Cost)}.";
            return status;
        }

        private static string ReadActivity(EntityManager manager, Entity robot, ProgramExecution execution, double now)
        {
            bool hasProgress = manager.HasComponent<ActionProgress>(robot);
            var progress = hasProgress ? manager.GetComponentData<ActionProgress>(robot) : default;
            bool moving = manager.HasComponent<MoveIntent>(robot) && manager.IsComponentEnabled<MoveIntent>(robot);
            bool turning = manager.HasComponent<TurnIntent>(robot) && manager.IsComponentEnabled<TurnIntent>(robot);
            if (moving && hasProgress) return ReadMovement(manager.GetComponentData<MoveIntent>(robot), progress);
            if (turning && hasProgress)
            {
                var turn = manager.GetComponentData<TurnIntent>(robot);
                return $"Поворачивается: {Number(math.degrees(progress.Travelled))}° из {Number(math.abs(turn.Degrees))}°.";
            }

            return execution.Activity switch
            {
                ExecutionActivity.WaitingTimer => "Ждёт по команде" + Remaining(execution.ActivityUntil, now),
                ExecutionActivity.WaitingCondition => "Ждёт, пока условие станет истинным. Следующий блок пока не выполняется.",
                ExecutionActivity.WaitingCooldown => "Ждёт перезарядки атаки" + Remaining(execution.ActivityUntil, now),
                ExecutionActivity.WaitingEnergy => "Ждёт восстановления стамины для атаки.",
                ExecutionActivity.WaitingShot => "Ждёт завершения выстрела.",
                ExecutionActivity.Dashing => "Выполняет толчок" + Remaining(execution.ActivityUntil, now),
                ExecutionActivity.Navigating => "Выполняет движение к цели по маршруту.",
                ExecutionActivity.Moving or ExecutionActivity.Turning when hasProgress && progress.Status == ActionStatus.Completed
                    => "Действие завершено. Переходит к следующей команде.",
                ExecutionActivity.Moving => "Готовится двигаться.",
                ExecutionActivity.Turning => "Готовится повернуться.",
                _ => "Выполняет программу. Короткие команды могут смениться за один шаг игры."
            };
        }

        private static string ReadMovement(MoveIntent move, ActionProgress progress)
        {
            // Arena cells are one world unit wide, as defined by CellCoordinates.
            string status = move.Limit switch
            {
                MoveLimit.Seconds => $"Едет: {Number(progress.Elapsed)} из {Number(move.Amount)} с.",
                MoveLimit.UntilCollision => $"Едет до столкновения. Пройдено {Number(progress.Travelled)} клеток.",
                _ => $"Едет: {Number(progress.Travelled)} из {Number(move.Amount)} клеток."
            };
            if (progress.Collided) status += "\nКонтакт с препятствием.";
            return status;
        }

        private static string Remaining(double until, double now) => double.IsNaN(until) || double.IsInfinity(until)
            ? "." : $": осталось {Number(Math.Max(0, until - now))} с.";
    }
}

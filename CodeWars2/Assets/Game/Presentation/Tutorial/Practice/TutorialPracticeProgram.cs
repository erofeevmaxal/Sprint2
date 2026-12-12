using System;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Presentation.Tutorial
{
    public static class TutorialPracticeProgram
    {
        public static PracticeProgramKind Match(RobotProgram program) => Match(program, out _, out _, out _);

        internal static PracticeProgramKind Match(RobotProgram program, out string moveId,
            out string turnId, out string waitId)
        {
            moveId = turnId = waitId = null;
            if (program == null || program.States.Count != 2 || program.InitialState == program.DefaultState)
                return PracticeProgramKind.None;

            var start = program.InitialState.Body.Commands;
            var update = program.DefaultState.Body.Commands;
            if (start.Count == 0 && update.Count == 2
                && update[0] is ShootingCommand { Action: ShootingAction.Shoot, Target: null }
                && update[1] is WaitCommand shootingWait && IsOneSecond(shootingWait))
            {
                waitId = shootingWait.SourceBlockId;
                return PracticeProgramKind.Shooter;
            }

            if (start.Count != 1 || start[0] is not RepeatCommand repeat || repeat.Count != 4
                || repeat.Body.Commands.Count != 2 || update.Count != 1
                || update[0] is not WaitCommand routeWait || !IsOneSecond(routeWait))
                return PracticeProgramKind.None;

            var body = repeat.Body.Commands;
            if (body[0] is not MoveCommand move || move.Limit != MoveLimit.Distance || !Near(move.Amount, 1)
                || body[1] is not TurnCommand turn || turn.Absolute || !Near(turn.Degrees, 90))
                return PracticeProgramKind.None;

            moveId = move.SourceBlockId;
            turnId = turn.SourceBlockId;
            waitId = routeWait.SourceBlockId;
            return PracticeProgramKind.Route;
        }

        private static bool IsOneSecond(WaitCommand wait) => wait.Condition == null
            && (wait.Duration is LiteralExpression<int> duration ? duration.Value == 1
                : wait.Duration == null && Near(wait.Seconds, 1));

        private static bool Near(float actual, float expected) => Math.Abs(actual - expected) < 0.0001f;
    }
}

using System.Linq;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Rules;
using Unity.Entities;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private Entity tracedRobot;
        private RobotProgram tracedProgram;
        private Command tracedStep;
        private string lastRuleCaption = "";

        private string LiveRuleCaption()
        {
            var robot = !TrainingSession.Advanced && TrainingSession.Stage == TrainingStage.PushWall
                ? arena.Pusher : arena.Shooter;
            if (world == null || !world.IsCreated || !world.EntityManager.HasComponent<ProgramExecution>(robot))
                return "";
            var execution = world.EntityManager.GetComponentObject<ProgramExecution>(robot);
            if (tracedRobot != robot || (execution.Program != null && tracedProgram != execution.Program))
            {
                tracedRobot = robot;
                tracedProgram = execution.Program;
                tracedStep = null;
                lastRuleCaption = "";
            }
            // The executor clears its current instruction between cycles and stops on success.
            // Keep the last observed action visible while the learner inspects its effect.
            if (execution.LastRuleStep != null && execution.LastRuleStep != tracedStep)
            {
                tracedStep = execution.LastRuleStep;
                lastRuleCaption = DescribeRuleStep(execution.Program, tracedStep);
            }
            return lastRuleCaption;
        }

        private static string DescribeRuleStep(RobotProgram program, Command step)
        {
            var commands = program?.InitialState.Body.Commands;
            if (commands == null || commands.Count == 0 || commands[0] is not ChooseLine choose) return "";
            for (int row = 0; row < choose.Lines.Count; row++)
            {
                var (line, body) = choose.Lines[row];
                if (!body.Commands.Contains(step)) continue;
                string action;
                if (step is WaitCommand wait) action = $"Ждать {wait.Seconds:0.#} с";
                else if (step is TurnCommand turn)
                    action = $"Повернуться · {(turn.Absolute ? "карта" : "робот")} {turn.Degrees:0}°";
                else if (step is RuleAction rule)
                {
                    action = RuleEditor.Label(rule.SourceKind);
                    if (rule.Block.ForwardMove)
                        action += rule.Block.WholePath ? $" вперёд {rule.Block.Amount} с" : " вперёд";
                    else if (rule.Block.PathMove)
                        action += " по пути";
                    else if (rule.Block.Target == RuleTarget.Point && rule.Book.Find(rule.Block.Point) is Waypoint point)
                        action += " · " + point.Name;
                }
                else return "";
                return $"Строка {row + 1} · {RuleEditor.Label(line.Test.Kind)} → {action}";
            }
            return "";
        }
    }
}

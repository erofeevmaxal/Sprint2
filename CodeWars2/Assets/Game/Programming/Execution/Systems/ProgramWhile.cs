using Sprint2.Programming.Model.Commands;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private static Dispatch While(WhileCommand command, ProgramExecution execution, ObjectProgramContext context)
        {
            if (!ProgramExpressionEvaluator.Boolean(command.Condition, context)) return Dispatch.Continue;

            execution.Request.ClearInstruction();
            execution.Frames.Add(new ExecutionFrame(command.Body, 1, command.SourceBlockId));
            return Dispatch.Retry;
        }
    }
}

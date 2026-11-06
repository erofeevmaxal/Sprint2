using Sprint2.Programming.Model.Commands;
using Sprint2.Robots;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;

namespace Sprint2.Programming.Execution
{
    [DisableAutoCreation]
    public partial class ProgramExecutorSystem : SystemBase
    {
        private const int InstructionsPerTick = 128;

        protected override void OnUpdate()
        {
            foreach (var (execution, entity) in SystemAPI.Query<ProgramExecution>().WithEntityAccess())
            {
                if (execution.Program == null || execution.Waiting || execution.Warning != null) continue;

                try { Advance(execution, entity); }
                catch (ProgramEvaluationException error)
                {
                    execution.SourceBlockId = error.SourceBlockId;
                    execution.Warning = error.Message;
                }
            }
        }

        private void Advance(ProgramExecution execution, Entity entity)
        {
            var robot = EntityManager.GetComponentData<ProgramExecutor>(entity).Robot;
            var context = new ObjectProgramContext(EntityManager, robot, execution);
            for (int work = 0; work < InstructionsPerTick; work++)
            {
                if (execution.Frames.Count == 0)
                {
                    execution.EnterState(execution.Program.DefaultState);
                    execution.SourceBlockId = null;
                    return;
                }

                int top = execution.Frames.Count - 1;
                var frame = execution.Frames[top];
                if (frame.Index == frame.Sequence.Commands.Count)
                {
                    frame.Remaining--;
                    if (frame.Remaining > 0)
                    {
                        frame.Index = 0;
                        execution.Frames[top] = frame;
                    }
                    else execution.Frames.RemoveAt(top);
                    continue;
                }

                var command = frame.Sequence.Commands[frame.Index++];
                execution.Frames[top] = frame;
                execution.SourceBlockId = command.SourceBlockId;

                switch (command)
                {
                    case VariableCommand variable:
                        ObjectCommandActions.Assign(variable, context, execution);
                        break;
                    case LaunchObjectCommand launch:
                        ObjectCommandActions.Launch(EntityManager, robot, launch, context, execution);
                        return;
                    case TakePaintCommand:
                        execution.LastActionSucceeded = RobotPaintTransfer.Take(EntityManager, robot);
                        execution.LastActionResult = execution.LastActionSucceeded
                            ? "Краска получена" : "Краска недоступна или запас полон";
                        return;
                    case MoveToObjectCommand navigate:
                        if (ObjectCommandActions.MoveTo(EntityManager, entity, navigate, context, execution))
                            Request(execution, entity);
                        return;
                    case MoveCommand move:
                        EntityManager.SetComponentData(entity, new MoveIntent { Limit = move.Limit, Amount = move.Amount });
                        EntityManager.SetComponentEnabled<MoveIntent>(entity, true);
                        Request(execution, entity);
                        return;
                    case TurnCommand turn:
                        EntityManager.SetComponentData(entity, new TurnIntent { Degrees = turn.Degrees });
                        EntityManager.SetComponentEnabled<TurnIntent>(entity, true);
                        Request(execution, entity);
                        return;
                    case RepeatCommand repeat:
                        execution.Frames.Add(new ExecutionFrame(repeat.Body, repeat.Count));
                        break;
                    case IfCommand condition:
                        execution.Frames.Add(new ExecutionFrame(ProgramExpressionEvaluator.Boolean(condition.Condition, context)
                            ? condition.Then : condition.Else, 1));
                        break;
                    case ChangeStateCommand change:
                        execution.EnterState(execution.Program.States[change.TargetStateName]);
                        break;
                    case SequenceCommand sequence:
                        execution.Frames.Add(new ExecutionFrame(sequence, 1));
                        break;
                }
            }
        }

        private void Request(ProgramExecution execution, Entity entity)
        {
            execution.Waiting = true;
            EntityManager.SetComponentData(entity, new ActionProgress { Status = ActionStatus.Requested });
        }
    }
}

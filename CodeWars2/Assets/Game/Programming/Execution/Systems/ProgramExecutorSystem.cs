using Sprint2.Equipment;
using Sprint2.Match;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Programming.Execution
{
    [DisableAutoCreation]
    public partial class ProgramExecutorSystem : SystemBase
    {
        private const int InstructionsPerTick = 128;
        private enum Dispatch { Continue, Yield, Retry }

        protected override void OnUpdate()
        {
            double now = SystemAPI.Time.ElapsedTime;
            float cooldown = SystemAPI.TryGetSingleton<MatchState>(out var match) ? match.RequestCooldownSeconds : 5;
            foreach (var (execution, entity) in SystemAPI.Query<ProgramExecution>().WithEntityAccess())
            {
                if (execution.Program == null || execution.Warning != null) continue;

                execution.CanRequest = now >= execution.Request.ReadyAt && execution.Request.Pending == PlayerRequestKind.None;
                if (execution.Waiting && execution.Movement == null) continue;
                if (execution.AwaitingPlayer && !CanContinueRequest(entity, execution, now)) continue;

                var robot = EntityManager.GetComponentData<ProgramExecutor>(entity).Robot;
                try { Advance(execution, entity, robot, now, cooldown); }
                catch (ProgramEvaluationException error)
                {
                    if (execution.Movement != null) StopMovement(execution, entity, robot);
                    execution.Request.ClearInstruction();
                    execution.AwaitingPlayer = false;
                    execution.SourceBlockId = error.SourceBlockId;
                    execution.Warning = error.Message;
                }
            }
        }

        private bool CanContinueRequest(Entity executor, ProgramExecution execution, double now)
        {
            var request = execution.Request;
            if (request.Pending == PlayerRequestKind.None) return now >= request.ReadyAt;
            if (!EntityManager.HasComponent<PlayerProgramInput>(executor)) return false;

            var input = EntityManager.GetComponentData<PlayerProgramInput>(executor);
            return input.Kind == request.Pending && input.Sequence == request.Sequence;
        }

        private void Advance(ProgramExecution execution, Entity entity, Entity robot, double now, float cooldown)
        {
            var context = new ObjectProgramContext(EntityManager, robot, execution, entity, now, cooldown);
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
                execution.Request.Begin(command);
                execution.AwaitingPlayer = false;

                Dispatch result;
                try { result = Execute(command, execution, context, entity, robot, now); }
                catch (PlayerRequestPending)
                {
                    execution.AwaitingPlayer = true;
                    result = Dispatch.Retry;
                }

                if (result == Dispatch.Retry)
                {
                    frame.Index--;
                    execution.Frames[top] = frame;
                    return;
                }

                execution.Request.ClearInstruction();
                if (result == Dispatch.Yield) return;
            }
        }

        private Dispatch Execute(Command command, ProgramExecution execution, ObjectProgramContext context,
            Entity entity, Entity robot, double now)
        {
            switch (command)
            {
                case TargetMovementCommand targetMovement:
                    return MoveTarget(targetMovement, execution, context, entity, robot, now);
                case ExploreCommand explore:
                    return ExploreArea(explore, execution, context, entity, robot, now);
                case BreakCommand:
                    BreakLoop(execution, entity, robot);
                    return Dispatch.Continue;
                case CannonCommand cannon:
                    return ControlCannon(cannon, execution, context, robot);
                case ShootingCommand shooting:
                    return Shoot(shooting, execution, context, robot);
                case VariableCommand variable:
                    ObjectCommandActions.Assign(variable, context, execution);
                    return Dispatch.Continue;
                case AbilityCommand:
                    Result(execution, false, "Эффект команды пока недоступен");
                    return Dispatch.Yield;
                case EquipmentCommand equipment:
                    if (equipment.Target == null)
                    {
                        var slot = EntityManager.GetComponentData<RobotEquipment>(robot);
                        slot.AutoPickupDisabled = !equipment.AutoPickup;
                        EntityManager.SetComponentData(robot, slot);
                        Result(execution, true, "Настройка автоподбора применена");
                    }
                    else
                    {
                        bool changed = ModuleEquipment.TryCollect(EntityManager, robot, context.Resolve(equipment.Target), now, true);
                        Result(execution, changed, changed ? "Апгрейд подобран" : "Апгрейд недоступен");
                    }
                    return Dispatch.Yield;
                case TakePaintCommand paint:
                    float amount = paint.Amount == null ? float.PositiveInfinity : ProgramExpressionEvaluator.Number(paint.Amount, context);
                    bool taken = RobotPaintTransfer.Take(EntityManager, robot, amount);
                    Result(execution, taken, taken ? "Краска получена" : "Краска недоступна или запас полон");
                    return Dispatch.Yield;
                case MoveToObjectCommand navigate:
                    if (ObjectCommandActions.MoveTo(EntityManager, entity, navigate, context, execution))
                        Request(execution, entity);
                    return Dispatch.Yield;
                case PointMovementCommand pointMovement:
                    return MovePoint(pointMovement, execution, context, entity, robot);
                case MoveCommand move:
                    EntityManager.SetComponentData(entity, new MoveIntent { Limit = move.Limit, Amount = move.Amount });
                    EntityManager.SetComponentEnabled<MoveIntent>(entity, true);
                    Request(execution, entity);
                    return Dispatch.Yield;
                case TurnCommand turn:
                    float degrees = turn.Degrees;
                    if (turn.Absolute)
                    {
                        float angle = math.radians(degrees);
                        degrees = TurnIntentSystem.ClockwiseDegreesTo(EntityManager.GetComponentData<LocalTransform>(robot).Rotation,
                            new float2(math.sin(angle), math.cos(angle)));
                    }
                    Turn(execution, entity, degrees);
                    return Dispatch.Yield;
                case TurnToCommand turnTo:
                    var point = context.TargetPosition(turnTo.Target);
                    var pose = EntityManager.GetComponentData<LocalTransform>(robot);
                    var offset = point - pose.Position.xy;
                    Turn(execution, entity, TurnIntentSystem.ClockwiseDegreesTo(pose.Rotation, offset));
                    return Dispatch.Yield;
                case WaitCommand wait:
                    return Wait(wait, execution, context, now);
                case WhileCommand loop:
                    return While(loop, execution, context);
                case RepeatCommand repeat:
                    execution.Frames.Add(new ExecutionFrame(repeat.Body, repeat.Count, repeat.SourceBlockId));
                    return Dispatch.Continue;
                case IfCommand condition:
                    execution.Frames.Add(new ExecutionFrame(ProgramExpressionEvaluator.Boolean(condition.Condition, context)
                        ? condition.Then : condition.Else, 1));
                    return Dispatch.Continue;
                case SwitchCommand choice:
                    execution.Frames.Add(new ExecutionFrame(SelectCase(choice, context), 1));
                    return Dispatch.Continue;
                case ChangeStateCommand change:
                    if (execution.Movement != null)
                    {
                        foreach (var movement in execution.Explorations.Values)
                        {
                            movement.Navigating = false;
                            movement.BodyRunning = false;
                            movement.NextActionAt = double.NaN;
                        }
                        PauseExplore(execution, entity, robot);
                    }
                    execution.ResumeAt = double.NaN;
                    execution.EnterState(execution.Program.States[change.TargetStateName]);
                    return Dispatch.Continue;
                case SequenceCommand sequence:
                    execution.Frames.Add(new ExecutionFrame(sequence, 1));
                    return Dispatch.Continue;
                default:
                    return Dispatch.Continue;
            }
        }

        private static SequenceCommand SelectCase(SwitchCommand command, ObjectProgramContext context)
        {
            var value = context.Evaluate(command.Value);
            foreach (var item in command.Cases)
                if (Equals(value, context.Evaluate(item.Value))) return item.Body;
            return command.Default;
        }

        private static Dispatch Wait(WaitCommand command, ProgramExecution execution, ObjectProgramContext context, double now)
        {
            if (command.Condition != null)
            {
                if (ProgramExpressionEvaluator.Boolean(command.Condition, context)) return Dispatch.Continue;
                execution.Request.ClearInstruction();
                return Dispatch.Retry;
            }

            if (double.IsNaN(execution.ResumeAt)) execution.ResumeAt = now + (command.Duration == null ? command.Seconds
                : math.max(0, ProgramExpressionEvaluator.Number(command.Duration, context)));
            if (now < execution.ResumeAt) return Dispatch.Retry;
            execution.ResumeAt = double.NaN;
            return Dispatch.Continue;
        }

        private static void Result(ProgramExecution execution, bool success, string text)
        {
            execution.LastActionSucceeded = success;
            execution.LastActionResult = text;
        }

        private void Request(ProgramExecution execution, Entity entity)
        {
            execution.Waiting = true;
            EntityManager.SetComponentData(entity, new ActionProgress { Status = ActionStatus.Requested });
        }

        private void Turn(ProgramExecution execution, Entity executor, float degrees)
        {
            EntityManager.SetComponentData(executor, new TurnIntent { Degrees = degrees });
            EntityManager.SetComponentEnabled<TurnIntent>(executor, true);
            Request(execution, executor);
        }
    }
}

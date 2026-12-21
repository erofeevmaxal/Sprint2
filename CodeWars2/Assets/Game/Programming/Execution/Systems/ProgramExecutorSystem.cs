using Sprint2.Robots.Shooting;
using Sprint2.Equipment;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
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
            if (DeathSignals.Count > 0) DeathSignals.RemoveAll(p => now - p.SentAt >= 1);
            bool hasReports = SystemAPI.TryGetSingletonBuffer<WorldObjects.Combat.CombatEvent>(out var reports);
            if (SystemAPI.TryGetSingleton<Match.MatchState>(out var match) && signalRound != match.RoundNumber)
            {
                signalRound = match.RoundNumber;
                signals.Clear();
                outgoing.Clear();
                pulseTimes.Clear();
                DeathSignals.Clear();
                if (hasReports) reports.Clear();
            }

            // Timer expiry and manual changes are visible on the next condition check.
            foreach (var pair in signals) UpdateChannel(pair.Key, pair.Value, now);
            if (outgoing.Count > 0) DeliverSignalEvents();

            foreach (var (execution, entity) in SystemAPI.Query<ProgramExecution>().WithEntityAccess())
            {
                if (execution.Program == null || execution.Warning != null) continue;

                var robot = EntityManager.GetComponentData<ProgramExecutor>(entity).Robot;
                if (EntityManager.HasComponent<RobotAttack>(robot))
                {
                    var attack = EntityManager.GetComponentData<RobotAttack>(robot);
                    if (attack.StunnedUntil > now) continue;
                }
                if (!double.IsNegativeInfinity(execution.LostAt) || execution.RulesProgram?.Lines.Count == 0) continue;
                if (execution.RulesProgram != null)
                {
                    if (LostObject(execution))
                    {
                        Halt(execution, entity, robot, now);
                        continue;
                    }
                    if (execution.Stopped) continue;
                    if (hasReports && reports.Length > 0) ObserveCombat(execution, robot, reports);
                    if (execution.Path != null) TrackPath(execution, entity, robot);
                }
                TrackDrive(execution, entity, robot);
                if (execution.Waiting && execution.Movement == null) continue;

                try { Advance(execution, entity, robot, now); }
                catch (ProgramEvaluationException error)
                {
                    if (execution.Movement != null) StopMovement(execution, entity, robot);
                    execution.SourceBlockId = error.SourceBlockId;
                    execution.Warning = error.Message;
                }
            }

            if (hasReports) reports.Clear();
            // Robot events are published together, independent of ECS iteration order.
            if (outgoing.Count > 0) DeliverSignalEvents();
        }

        private void Advance(ProgramExecution execution, Entity entity, Entity robot, double now)
        {
            var context = new ObjectProgramContext(EntityManager, robot, execution);
            for (int work = 0; work < InstructionsPerTick; work++)
            {
                if (execution.Frames.Count == 0)
                {
                    execution.ActiveSignalEvent = false;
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
                var result = Execute(command, execution, context, entity, robot, now);

                if (result == Dispatch.Retry)
                {
                    frame.Index--;
                    execution.Frames[top] = frame;
                    return;
                }

                if (result == Dispatch.Yield) return;
            }
        }

        private Dispatch Execute(Command command, ProgramExecution execution, ObjectProgramContext context,
            Entity entity, Entity robot, double now)
        {
            switch (command)
            {
                case Rules.ChooseLine program:
                    SelectLine(program, execution, robot);
                    return Dispatch.Continue;
                case Rules.RuleAction action:
                    execution.LastRuleStep = action;
                    return RunAction(action, execution, entity, robot, now);
                case TargetMovementCommand targetMovement:
                    return MoveTarget(targetMovement, execution, context, entity, robot, now);
                case ExploreCommand explore:
                    return ExploreArea(explore, execution, context, entity, robot, now);
                case BreakCommand:
                    BreakLoop(execution, entity, robot);
                    return Dispatch.Continue;
                case ShootingCommand shooting:
                    if (shooting.Action == ShootingAction.Shoot && shooting.Target == null &&
                        EntityManager.HasComponent<Sprint2.Robots.Shooting.RobotAttack>(robot))
                        return Attack(execution, robot, now);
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
                case MoveToObjectCommand navigate:
                    if (ObjectCommandActions.MoveTo(EntityManager, entity, navigate, context, execution))
                        Request(execution, entity);
                    return Dispatch.Yield;
                case PointMovementCommand pointMovement:
                    return MovePoint(pointMovement, execution, context, entity, robot);
                case MoveCommand move:
                    execution.LastRuleStep = move;
                    EntityManager.SetComponentData(entity, new MoveIntent { Limit = move.Limit, Amount = move.Amount });
                    EntityManager.SetComponentEnabled<MoveIntent>(entity, true);
                    Request(execution, entity);
                    return Dispatch.Yield;
                case TurnCommand turn:
                    execution.LastRuleStep = turn;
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
                    execution.LastRuleStep = wait;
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

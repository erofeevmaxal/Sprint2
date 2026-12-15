using System.Collections.Generic;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Unity.Entities;
using Sprint2.WorldObjects.Selection;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private readonly Dictionary<(int Player, SignalColor Color), RuleSignal> signals = new();
        private readonly Dictionary<(int Player, SignalColor Color), (bool On, double Until)> manual = new();
        private readonly Dictionary<(int Player, SignalColor Color), double> pulseTimes = new();
        private readonly List<(int Player, SignalColor Color, RuleSignal Signal)> outgoing = new();
        private int signalRound;

        internal double PulseTime(int player, SignalColor color) =>
            pulseTimes.TryGetValue((player, color), out var time) ? time : double.NegativeInfinity;

        internal bool SignalOn(int player, SignalColor color) => ReadSignal((player, color), out _);

        internal void ToggleSignal(int player, SignalColor color)
        {
            var key = (player, color);
            bool on = !SignalOn(player, color);
            if (on) signals[key] = new RuleSignal { Until = double.PositiveInfinity };
            else signals.Remove(key);

            // Keep the new state visible to receivers while robots can still publish their next update.
            manual[key] = (on, World.Time.ElapsedTime + 0.35);
        }

        private bool ReadSignal((int Player, SignalColor Color) key, out RuleSignal signal)
        {
            double now = World.Time.ElapsedTime;
            bool active = signals.TryGetValue(key, out signal) && signal.Until > now;
            if (!manual.TryGetValue(key, out var change) || change.Until <= now) return active;

            if (!active) signal = default;
            return change.On;
        }

        private void Send(RuleAction action, ProgramExecution execution, Entity robot, double now)
        {
            var block = action.Block;
            var key = (EntityManager.GetComponentData<RobotIdentity>(robot).Player, block.Signal);
            var signal = new RuleSignal();
            if (block.UsesSignal)
                signal = execution.Received;
            else if (block.SendsData && block.Point != 0)
            {
                var point = action.Book.Find(block.Point);
                if (point == null) return;
                signal.Data = point.IsObject ? RuleTarget.SignalObject : RuleTarget.SignalPosition;
                signal.Object = point.Bound;
                signal.ObjectId = point.ObjectId;
                signal.Position = point.Position;
            }
            else if (block.SendsData && block.Target == RuleTarget.Condition)
            {
                var target = execution.ConditionTarget;
                if (!EntityManager.HasComponent<ObjectReferenceId>(target)) return;
                signal.Data = RuleTarget.SignalObject;
                signal.Object = target;
                signal.ObjectId = EntityManager.GetComponentData<ObjectReferenceId>(target).Value;
            }
            else if (block.SendsData)
            {
                signal.Data = RuleTarget.SignalPosition;
                signal.Position = block.Target == RuleTarget.SelfPosition ? Position(robot) : execution.ConditionPosition;
            }

            signal.Until = block.Mode == SignalMode.Timed ? now + block.Amount : double.PositiveInfinity;
            if (block.Mode == SignalMode.Pulse)
            {
                pulseTimes[key] = now;
                outgoing.Add((key.Player, block.Signal, signal));
            }
            else if (block.Mode == SignalMode.Off) signals.Remove(key);
            else signals[key] = signal;

            execution.SentColor = block.Signal;
            execution.SentOff = block.Mode == SignalMode.Off;
            execution.SignalSequence++;
        }

        // Publish after all robots advance, so delivery is independent of ECS iteration order.
        private void DeliverPulses()
        {
            foreach (var (execution, executor) in SystemAPI.Query<ProgramExecution, RefRO<ProgramExecutor>>())
            {
                if (execution.Stopped || execution.RulesProgram == null) continue;
                foreach (var (player, color, message) in outgoing)
                {
                    if (executor.ValueRO.Player != player) continue;
                    foreach (var (line, _) in execution.RulesProgram.Lines)
                    {
                        if (line.SignalTest?.Signal != color) continue;
                        if (message.Data == default && line.Actions.Exists(action => action.UsesSignal)) continue;
                        if (!execution.Pulses.TryGetValue(color, out var queue))
                            execution.Pulses.Add(color, queue = new Queue<RuleSignal>());
                        queue.Enqueue(message);
                        break;
                    }
                }
            }
            outgoing.Clear();
        }

        private bool Receive(RuleLine line, Entity robot, ProgramExecution execution, out RuleSignal signal,
            out bool pulse)
        {
            var test = line.SignalTest;
            signal = default;
            pulse = execution.Pulses.TryGetValue(test.Signal, out var queue) && queue.TryPeek(out signal);
            bool on = pulse || ReadSignal((EntityManager.GetComponentData<RobotIdentity>(robot).Player, test.Signal), out signal);
            if (test.SignalOff)
            {
                signal = default;
                return !on;
            }
            return on && (signal.Data != default || !line.Actions.Exists(block => block.UsesSignal));
        }
    }
}

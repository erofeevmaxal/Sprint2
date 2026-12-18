using System.Collections.Generic;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Unity.Entities;
using Sprint2.WorldObjects.Selection;

namespace Sprint2.Programming.Execution
{
    public partial class ProgramExecutorSystem
    {
        private readonly Dictionary<(int Player, SignalColor Color), SignalChannel> signals = new();
        private readonly Dictionary<(int Player, SignalColor Color), double> pulseTimes = new();
        private readonly List<(int Player, SignalColor Color, RuleSignal Signal, bool Switched)> outgoing = new();
        private int signalRound;

        internal double PulseTime(int player, SignalColor color) =>
            pulseTimes.TryGetValue((player, color), out var time) ? time : double.NegativeInfinity;

        internal bool SignalOn(int player, SignalColor color) => ReadSignal((player, color), out _);

        private SignalChannel Channel((int Player, SignalColor Color) key)
        {
            if (!signals.TryGetValue(key, out var channel)) signals.Add(key, channel = new SignalChannel());
            return channel;
        }

        internal void ToggleSignal(int player, SignalColor color) => SetSignal(player, color, !SignalOn(player, color));

        internal void SetSignal(int player, SignalColor color, bool on)
        {
            var key = (player, color);
            var channel = Channel(key);
            double now = Composition.RobotSimulationGroup.Now(World);
            UpdateChannel(key, channel, now);
            channel.ManualOn = on;
            channel.ManualUntil = now + 0.35;
            channel.Level = channel.ManualOn ? new RuleSignal { Until = double.PositiveInfinity } : default;
            UpdateChannel(key, channel, now);
        }

        private bool ReadSignal((int Player, SignalColor Color) key, out RuleSignal signal)
        {
            signal = default;
            return signals.TryGetValue(key, out var channel) && channel.Read(Composition.RobotSimulationGroup.Now(World), out signal);
        }

        private void UpdateChannel((int Player, SignalColor Color) key, SignalChannel channel, double now)
        {
            bool on = channel.Read(now, out var message);
            if (channel.On != on)
            {
                pulseTimes[key] = now;
                if (!Multiplayer.LanSession.Client)
                    outgoing.Add((key.Player, key.Color, on ? message : channel.LastMessage, true));
            }
            channel.On = on;
            channel.LastMessage = message;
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
                outgoing.Add((key.Player, block.Signal, signal, false));
            }
            else
            {
                var channel = Channel(key);
                channel.Level = block.Mode == SignalMode.Off ? default : signal;
                UpdateChannel(key, channel, now);
            }

            execution.SentColor = block.Signal;
            execution.SentOff = block.Mode == SignalMode.Off;
            execution.SignalSequence++;
        }

        private void DeliverSignalEvents()
        {
            foreach (var (execution, executor) in SystemAPI.Query<ProgramExecution, RefRO<ProgramExecutor>>())
            {
                if (execution.Stopped || execution.RulesProgram == null) continue;
                foreach (var (player, color, message, switched) in outgoing)
                {
                    if (executor.ValueRO.Player != player) continue;
                    foreach (var (line, _) in execution.RulesProgram.Lines)
                    {
                        var test = line.SignalTest;
                        if (test?.Signal != color || switched && !test.SignalSwitched) continue;
                        if (message.Data == default && line.Actions.Exists(action => action.UsesSignal)) continue;
                        if (!execution.ActiveSignalEvent || execution.ActiveLine?.SignalTest?.Signal != color)
                            execution.SignalEvents.TryAdd(color, (message, switched));
                        break;
                    }
                }
            }
            outgoing.Clear();
        }

        private bool Receive(RuleLine line, Entity robot, ProgramExecution execution, out RuleSignal signal,
            out bool triggered)
        {
            var test = line.SignalTest;
            signal = default;
            triggered = false;
            if (execution.SignalEvents.TryGetValue(test.Signal, out var pending)
                && (!pending.Switched || test.SignalSwitched))
            {
                triggered = true;
                signal = pending.Message;
            }

            bool on = triggered || !test.SignalSwitched &&
                ReadSignal((EntityManager.GetComponentData<RobotIdentity>(robot).Player, test.Signal), out signal);
            if (test.SignalOff)
            {
                signal = default;
                return !on;
            }
            return on && (signal.Data != default || !line.Actions.Exists(block => block.UsesSignal));
        }
    }
}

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
        private int signalRound;

        private void Send(RuleAction action, ProgramExecution execution, Entity robot, double now)
        {
            var block = action.Block;
            var key = (EntityManager.GetComponentData<RobotIdentity>(robot).Player, block.Signal);
            if (block.Mode == SignalMode.Off)
            {
                signals.Remove(key);
                return;
            }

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
                signal.Position = execution.ConditionPosition;
            }

            signal.Until = block.Mode == SignalMode.Timed ? now + block.Amount : double.PositiveInfinity;
            signals[key] = signal;
        }

        private bool Receive(RuleLine line, Entity robot, out RuleSignal signal)
        {
            var key = (EntityManager.GetComponentData<RobotIdentity>(robot).Player, line.Test.Signal);
            if (!signals.TryGetValue(key, out signal) || signal.Until <= World.Time.ElapsedTime) return false;

            return signal.Data != default || !line.Actions.Exists(block => block.UsesSignal);
        }
    }
}

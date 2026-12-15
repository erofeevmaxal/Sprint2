using Sprint2.Programming.Rules;

namespace Sprint2.Programming.Execution
{
    internal sealed class SignalChannel
    {
        internal RuleSignal Level;
        internal bool ManualOn;
        internal double ManualUntil;
        internal bool On;
        internal RuleSignal LastMessage;

        // A manual change briefly overrides robot writes. Observe only the effective signal.
        internal bool Read(double now, out RuleSignal message)
        {
            bool active = Level.Until > now;
            bool on = now < ManualUntil ? ManualOn : active;
            message = on && active ? Level : default;
            return on;
        }
    }
}

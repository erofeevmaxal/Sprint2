using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Programming.Rules
{
    public enum SignalColor { Red, Green, Blue, Yellow, Purple, Orange }
    public enum SignalMode { On, Off, Timed, Pulse, Switched }

    internal struct RuleSignal
    {
        internal double Until;
        internal Entity Object;
        internal int ObjectId;
        internal float2 Position;
        internal RuleTarget Data;
    }
}

using Unity.Entities;

namespace Sprint2.Match
{
    public struct RoundClock : IComponentData
    {
        public float Duration;
        public float Remaining;
        public double Elapsed;
        public CodingPhase Coding;
    }
}

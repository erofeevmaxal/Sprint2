using Sprint2.Lobby;
using Unity.Entities;

namespace Sprint2.Match
{
    public struct MatchState : IComponentData
    {
        public const int RoundCount = 5;
        public const int ProgrammingSeconds = 300;
        public const int SimulationSeconds = 60;

        public MatchPhase Phase;
        public int Round;
        public byte ReadyMask;
        public int RemainingSeconds;
        public bool FlagCaptured;
        public double Deadline;
    }
}

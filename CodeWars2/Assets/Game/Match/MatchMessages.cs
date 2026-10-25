using Sprint2.Lobby;
using Unity.NetCode;

namespace Sprint2.Match
{
    public enum RoundAction : byte { Ready, Surrender, Continue }

    public struct RoundActionRequest : IRpcCommand
    {
        public int Round;
        public MatchPhase Phase;
        public RoundAction Action;
        public bool Ready;
    }

    public struct MatchSnapshot : IRpcCommand
    {
        public MatchPhase Phase;
        public int Round;
        public byte ReadyMask;
        public int RemainingSeconds;
        public bool FlagCaptured;
        public int FirstScore;
        public int SecondScore;
        public int RoundWinner;
    }
}

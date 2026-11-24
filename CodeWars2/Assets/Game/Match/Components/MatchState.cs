using Unity.Entities;

namespace Sprint2.Match
{
    public struct MatchState : IComponentData
    {
        public bool Accumulation;
        public bool PlayerOneReady;
        public bool PlayerTwoReady;
        public bool Running;
        public bool Finished;
        public bool BlueBaseDestroyed;
        public bool RedBaseDestroyed;
        public int RoundNumber;
        public int RobotsPerPlayer;
        public bool SurrenderRequested;
        public bool NextRoundRequested;
    }
}

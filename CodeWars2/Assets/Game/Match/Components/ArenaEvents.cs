using Unity.Entities;

namespace Sprint2.Match
{
    // Counters retain events across multiple fixed steps between rendered frames.
    public struct ArenaEvents : IComponentData
    {
        public uint Deployments;
        public uint Shots;
        public uint Splashes;
        public uint RobotHits;
        public uint RobotLosses;
        public int CompletedAttackPlayers;
    }
}

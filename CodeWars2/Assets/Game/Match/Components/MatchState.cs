using Unity.Entities;

namespace Sprint2.Match
{
    public struct MatchState : IComponentData
    {
        public bool Accumulation;
        public bool Running;
        public float ScoreIntervalSeconds;
        public float EnemyTerritoryDamagePerSecond;
        public float ProjectileLifetimeSeconds;
        public int ProjectileMaxBounces;
        public float ProjectileFigureImpulse;
        public bool Finished;
        public bool BlueBaseDestroyed;
        public bool RedBaseDestroyed;
        public int RoundNumber;
        public int RobotsPerPlayer;
        public bool SurrenderRequested;
        public bool NextRoundRequested;
    }
}

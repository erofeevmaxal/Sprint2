using System;

namespace Sprint2.Balance
{
    [Serializable]
    public sealed class RoundBalance
    {
        public float MaxElixir = 10f;
        public float ElixirPerSecond = 1f;
        public float CodingElixir;
        public float InitialElixir = 5f;
        public float DeploymentRotationDegreesPerSecond = 180f;
        public float ScoreIntervalSeconds = 8f;
        public float RoundDurationSeconds = 120f;
        public Match.CodingWindow[] CodingTimes;
        public float EnemyTerritoryDamagePerSecond = 5f;
        public float ProjectileLifetimeSeconds = 20f;
        public int ProjectileMaxBounces = 5;
        public float ProjectileFigureImpulse = 1f;
    }
}

using System;

namespace Sprint2.Balance
{
    [Serializable]
    public sealed class RoundBalance
    {
        public float MaxElixir = 10f;
        public float ElixirPerSecond = 1f;
        public float InitialElixir = 5f;
        public float DeploymentRotationDegreesPerSecond = 180f;
        public float ScoreIntervalSeconds = 8f;
        public float RoundDurationSeconds = 120f;
        public float EnemyTerritoryDamagePerSecond = 5f;
        public float ProjectileLifetimeSeconds = 20f;
        public int ProjectileMaxBounces = 5;
        public float ProjectileFigureImpulse = 1f;
        public int ShooterCost = 3;
        public int TurtleCost = 6;
        public int HealerCost = 8;
        public int RamCost = 4;
        public int PushCost = 3;
    }
}

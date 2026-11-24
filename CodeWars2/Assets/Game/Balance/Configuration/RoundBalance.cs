using System;

namespace Sprint2.Balance
{
    [Serializable]
    public sealed class RoundBalance
    {
        public float MaxElixir = 10f;
        public float ElixirPerSecond = 1f;
        public float InitialElixir = 5f;
        public float RoundDurationSeconds = 120f;
        public float EnemyTerritoryDamagePerSecond = 5f;
        public int CommonCost = 3;
        public int TankCost = 6;
        public int BigCost = 8;
        public int SprayCost = 4;
        public int PushCost = 3;
    }
}

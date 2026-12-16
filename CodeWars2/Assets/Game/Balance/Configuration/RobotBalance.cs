using System;

namespace Sprint2.Balance
{
    [Serializable]
    public sealed class RobotBalance
    {
        public float Speed = 4f;
        public float AccelerationTime = 0.2f;
        public float BrakingTime = 0.2f;
        public float TurnSpeed = 180f;
        public float PaintCapacity = 20f;
        public float PaintRefillPerSecond = 5f;
        public float Health = 100f;
        public float Mass = 1f;
        public float AttackRecharge = 20f;
        public float AttackCost = 4f;
        public float AttackCooldown = 0.5f;
        public float AttackDamage = 10f;
        public float PushDistance = 2f;
        public float PushSpeed = 12f;
        public float PushRecoil;
        public float AttackSpreadDegrees = 6f;
        public int BurstCount = 1;
        public float BurstInterval = 0.1f;
        public float Healing;
        public float ProjectileSpeedMultiplier = 1f;
        public float StunSeconds;
        public float SpringDistance;
        public float ShieldRadius;
        public float ShieldSeconds;
        public float MaxStamina = 100f;
        public int AttackSpreadPairs = 0;
        public float AttackProjectileScale = 0.32f;
        public float AttackDamageMultiplier = 1f;
        public int AttackPaintRadius;
    }
}

using Unity.Entities;

namespace Sprint2.Robots.Shooting
{
    public enum RobotKind
    {
        Common, Tank, Big, Spray, Push
    }

    // Preserve the five serialized slots and the names used in the existing tutorial.
    public static class RobotRoles
    {
        public const RobotKind Shooter = RobotKind.Common;
        public const RobotKind Turtle = RobotKind.Tank;
        public const RobotKind Healer = RobotKind.Big;
        public const RobotKind Ram = RobotKind.Spray;
    }

    public struct RobotAttack : IComponentData
    {
        public RobotKind Kind;
        public bool Legacy;
        public double BlockedAt;
        public float Recharge;
        public float Cost;
        public float Cooldown;
        public float Damage;
        public float Paint;
        public float MaxPaint;
        public float DamageMultiplier;
        public float ProjectileScale;
        public int PaintRadius;
        public int SpreadPairs;
        public double ReadyAt;
        public double RechargeAt;
        public float SpreadDegrees;
        public int BurstCount;
        public float BurstInterval;
        public float Healing;
        public float StunSeconds;
        public float SpringDistance;
        public float ShieldRadius;
        public float ShieldSeconds;
        public double ShieldUntil;
        public double StunnedUntil;
        public double ReboundUntil;
        public int BurstLeft;
        public double NextBulletAt;
        public Unity.Mathematics.float2 Aim;
        public bool FireRequested;

        public bool HasEnoughPaint => Paint + 0.00001f >= Cost;

        public static bool IsStunned(EntityManager manager, Entity robot, double now) =>
            manager.HasComponent<RobotAttack>(robot) && manager.GetComponentData<RobotAttack>(robot).StunnedUntil > now;
    }
}

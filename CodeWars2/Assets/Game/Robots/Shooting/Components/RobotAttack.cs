using Unity.Entities;

namespace Sprint2.Robots.Shooting
{
    public enum RobotKind
    {
        Common, Tank, Big, Spray, Push
    }

    public struct RobotAttack : IComponentData
    {
        public RobotKind Kind;
        public float Recharge;
        public float Cost;
        public float Cooldown;
        public float Damage;
        public float Stamina;
        public double ReadyAt;
        public double BlockedAt;
        public bool FireRequested;
    }
}

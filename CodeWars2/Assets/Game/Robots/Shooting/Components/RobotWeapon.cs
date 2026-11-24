using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Robots.Shooting
{
    public struct RobotWeapon : IComponentData
    {
        public Entity BulletPrefab;
        public float Cooldown;
        public float BulletSpeed;
        public float SpreadDegrees;
        public double ReadyAt;
        public bool Continuous;
        public bool SingleRequested;
        public uint ShotsFired;
        public Entity Target;
        public float2 Position;
        public bool AimAtPosition;
        public int SalvosLeft;
        public double NextSalvoAt;
        public float2 BurstDirection;
    }
}

using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Paint
{
    public struct PaintProjectile : IComponentData
    {
        public Entity Source;
        public Entity SplashPrefab;
        public float2 Direction;
        public float Speed;
        public float AgeSeconds;
        public int Bounces;
        public int WallStrength;
        public float Damage;
        public float Healing;
        public float MuzzleDistance;
        public int PaintRadius;
    }
}

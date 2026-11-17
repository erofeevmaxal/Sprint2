using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Robots.Shooting
{
    public struct RobotBullet : IComponentData
    {
        public Entity Source;
        public float2 Direction;
        public float Speed;
        public float Remaining;
    }
}

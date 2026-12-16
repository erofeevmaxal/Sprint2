using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Walls
{
    public struct WallSpring : IComponentData
    {
        public const float Compression = 0.16f;
        public const float Duration = 0.54f;
        public Entity Pusher;
        public double Started;
        public float2 Direction;
        public float Distance;
    }
}

using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Walls
{
    public struct WallSpring : IComponentData
    {
        public const float Compression = 4f / 60;
        public const float Duration = 18f / 60;
        public Entity Pusher;
        public double Started;
        public float2 Direction;
        public float Distance;
        public float2 LocalContact;
        public float4x4 RestShape;
    }
}

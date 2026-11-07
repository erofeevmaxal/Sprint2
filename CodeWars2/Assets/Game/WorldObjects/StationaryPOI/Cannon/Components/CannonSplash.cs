using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Cannon
{
    internal struct CannonSplash : IComponentData
    {
        public float2 Velocity;
        public float Duration;
        public float TimeLeft;
        public float Size;
    }
}

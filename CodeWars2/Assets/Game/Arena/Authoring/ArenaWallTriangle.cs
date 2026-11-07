using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Arena
{
    public struct ArenaWallTriangle : IBufferElementData
    {
        public float2 A;
        public float2 B;
        public float2 C;
    }
}

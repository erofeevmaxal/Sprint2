using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Arena
{
    public struct ArenaSettings : IComponentData
    {
        public float CellSize;
    }

    public struct ArenaOutlinePoint : IBufferElementData
    {
        public float2 Position;
    }

    public struct ArenaWall : IBufferElementData
    {
        public float2 Start;
        public float2 End;
        public float Radius;
    }
}

using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Walls
{
    public struct Wall : IComponentData { }

    // Mesh coordinates stay local; ArenaWallTriangle contains the current world footprint.
    public struct WallShapeTriangle : IBufferElementData
    {
        public float2 A;
        public float2 B;
        public float2 C;
    }
}

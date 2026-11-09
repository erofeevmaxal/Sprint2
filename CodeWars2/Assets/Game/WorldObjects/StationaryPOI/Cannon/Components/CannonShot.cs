using Sprint2.Arena.Cells;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Cannon
{
    public struct CannonShot : IComponentData
    {
        public Entity Source;
        public Entity PaintDrop;
        public TerritoryOwner Color;
        public int2 SourceMinimum;
        public int2 SourceZoneMinimum;
        public int SourceZoneSide;
        public float2 Velocity;
    }
}

using Sprint2.Arena.Cells;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Match
{
    [InternalBufferCapacity(0)]
    public struct ScoredCell : IBufferElementData
    {
        public int2 Coordinate;
        public TerritoryOwner Owner;
    }
}

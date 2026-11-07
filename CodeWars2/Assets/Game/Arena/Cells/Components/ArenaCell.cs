using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Arena.Cells
{
    public struct ArenaCell : IComponentData
    {
        public int2 Coordinate;
        public bool OccupiedByWall;
        public bool OccupiedByBuilding;
        public bool Blocked => OccupiedByWall || OccupiedByBuilding;
    }
}

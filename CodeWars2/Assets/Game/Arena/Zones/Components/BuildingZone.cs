using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Arena.Zones
{
    // Lives on the spawn-point entity, separately from its spawned building.
    public struct BuildingZone : IComponentData
    {
        public int2 Minimum;
        public int SideCells;
        public int BlueCells;
        public int RedCells;
        public int NeutralCells;

        public int TotalCells => BlueCells + RedCells + NeutralCells;
    }
}

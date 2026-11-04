using Unity.Entities;

namespace Sprint2.Arena.Cells
{
    public enum TerritoryOwner : byte { Neutral, Blue, Red }

    public struct CellOwner : IComponentData
    {
        public TerritoryOwner Value;
    }
}

using Sprint2.Arena.Cells;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Match
{
    internal enum PlacementCellStatus { Open, Outside, Blocked, WrongOwner, Occupied }

    public partial class DeploymentSystem
    {
        internal PlacementCellStatus CheckPlacementCell(int player, int2 coordinate)
        {
            var color = player == 0 ? TerritoryOwner.Blue : TerritoryOwner.Red;
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
            {
                if (!cell.ValueRO.Coordinate.Equals(coordinate)) continue;
                if (cell.ValueRO.Blocked) return PlacementCellStatus.Blocked;
                if (owner.ValueRO.Value != color) return PlacementCellStatus.WrongOwner;
                return IsCellClear(CellCoordinates.Center(coordinate)) ? PlacementCellStatus.Open : PlacementCellStatus.Occupied;
            }
            return PlacementCellStatus.Outside;
        }
    }
}

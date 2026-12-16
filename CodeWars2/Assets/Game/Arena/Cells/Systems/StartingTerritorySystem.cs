using Sprint2.Affiliation;
using Sprint2.Training;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.Arena.Cells
{
    public struct StartingTerritory : IComponentData
    {
        public int Side;
        public bool Seeded;
    }

    [DisableAutoCreation]
    public partial class StartingTerritorySystem : SystemBase
    {
        protected override void OnCreate() => RequireForUpdate<ArenaCell>();

        protected override void OnUpdate()
        {
            foreach (var (territory, team, pose) in SystemAPI.Query<RefRW<StartingTerritory>,
                         RefRO<ColorAffiliation>, RefRO<LocalTransform>>())
            {
                if (territory.ValueRO.Seeded || team.ValueRO.Color == AffiliationColor.Neutral) continue;
                var color = team.ValueRO.Color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                int side = territory.ValueRO.Side;
                var min = CellCoordinates.FromPosition(pose.ValueRO.Position.xy) - side / 2;
                foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRW<CellOwner>>())
                {
                    if (cell.ValueRO.Blocked) continue;
                    int2 coordinate = cell.ValueRO.Coordinate;
                    int2 offset = coordinate - min;
                    bool owned = side == 0
                        ? (TrainingSession.Active
                            ? (coordinate.x < 0) == (color == TerritoryOwner.Blue)
                            : ArenaOwner(coordinate) == color)
                        : math.all(offset >= 0) && math.all(offset < side);
                    if (owned) owner.ValueRW.Value = color;
                    else if (side == 0 && owner.ValueRO.Value == color) owner.ValueRW.Value = TerritoryOwner.Neutral;
                }
                territory.ValueRW.Seeded = true;
            }
        }

        // The blue territory reaches across the lower lane, the red territory across the upper lane.
        private static TerritoryOwner ArenaOwner(int2 coordinate)
        {
            float y = coordinate.y + 0.5f;
            float blueEdge = y >= 7 ? -12 : y >= 0 ? -9 : y >= -8 ? 2 : 9;
            float redEdge = y >= 10 ? -10 : y >= 6 ? -5 : y >= 0 ? 1 : y >= -8 ? 6 : 10;
            float x = coordinate.x + 0.5f;
            if (x < blueEdge) return TerritoryOwner.Blue;
            if (x > redEdge) return TerritoryOwner.Red;
            return TerritoryOwner.Neutral;
        }
    }
}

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
                    if (side == 0)
                    {
                        owner.ValueRW.Value = TrainingSession.Active
                            ? (coordinate.x < 0 ? TerritoryOwner.Blue : TerritoryOwner.Red)
                            : ArenaOwner(coordinate);
                        continue;
                    }
                    int2 offset = coordinate - min;
                    if (math.all(offset >= 0) && math.all(offset < side)) owner.ValueRW.Value = color;
                }
                territory.ValueRW.Seeded = true;
            }
        }

        // The blue territory reaches across the lower lane, the red territory across the upper lane.
        private static TerritoryOwner ArenaOwner(int2 coordinate)
        {
            // Reflect the lower lane around the arena centre, keeping the boundary between cells.
            int edge = coordinate.y >= 8 ? -10 : coordinate.y >= 0 ? -4 : coordinate.y >= -8 ? 4 : 10;
            return coordinate.x < edge ? TerritoryOwner.Blue : TerritoryOwner.Red;
        }
    }
}

using Sprint2.Arena.Cells;
using Unity.Collections;
using Unity.Entities;

namespace Sprint2.Arena.Zones
{
    [DisableAutoCreation]
    public partial class ZoneCellCountSystem : SystemBase
    {
        private EntityQuery cells;

        protected override void OnCreate()
        {
            cells = GetEntityQuery(typeof(ArenaCell), typeof(CellOwner));
        }

        protected override void OnUpdate()
        {
            using var coordinates = cells.ToComponentDataArray<ArenaCell>(Allocator.Temp);
            using var owners = cells.ToComponentDataArray<CellOwner>(Allocator.Temp);

            foreach (var zone in SystemAPI.Query<RefRW<BuildingZone>>())
            {
                var value = zone.ValueRO;
                value.BlueCells = 0;
                value.RedCells = 0;
                value.NeutralCells = 0;

                for (int i = 0; i < coordinates.Length; i++)
                {
                    if (coordinates[i].Blocked || !ZoneBounds.Contains(value.Minimum, value.SideCells, coordinates[i].Coordinate)) continue;

                    switch (owners[i].Value)
                    {
                        case TerritoryOwner.Blue: value.BlueCells++; break;
                        case TerritoryOwner.Red: value.RedCells++; break;
                        default: value.NeutralCells++; break;
                    }
                }

                zone.ValueRW = value;
            }
        }
    }
}

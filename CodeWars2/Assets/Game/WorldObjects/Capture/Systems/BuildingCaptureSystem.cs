using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Capture
{
    [DisableAutoCreation]
    public partial class BuildingCaptureSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            foreach (var (zone, point) in SystemAPI.Query<RefRO<BuildingZone>, RefRO<SpawnPoint>>())
            {
                var building = point.ValueRO.SpawnedEntity;
                if (!SystemAPI.HasComponent<BuildingCaptureThreshold>(building)) continue;
                if (!SystemAPI.HasComponent<ColorAffiliation>(building)) continue;

                var cells = zone.ValueRO;
                if (cells.TotalCells == 0 || cells.BlueCells == cells.RedCells) continue;

                int threshold = SystemAPI.GetComponent<BuildingCaptureThreshold>(building).RequiredPercent;
                int dominant = cells.BlueCells > cells.RedCells ? cells.BlueCells : cells.RedCells;
                if (dominant * 100 < cells.TotalCells * threshold) continue;

                var color = cells.BlueCells > cells.RedCells ? AffiliationColor.Blue : AffiliationColor.Red;
                if (SystemAPI.GetComponent<ColorAffiliation>(building).Color == color) continue;
                SystemAPI.SetComponent(building, new ColorAffiliation { Color = color });
                if (SystemAPI.HasComponent<LocalTransform>(building))
                    PaintFootprint(SystemAPI.GetComponent<LocalTransform>(building).Position.xy, color);
            }
        }

        private void PaintFootprint(float2 position, AffiliationColor color)
        {
            var minimum = ZoneBounds.Minimum(CellCoordinates.Snap(position, CellCoordinates.BuildingSide),
                CellCoordinates.BuildingSide);
            var owner = color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;

            foreach (var (cell, paint) in SystemAPI.Query<RefRO<ArenaCell>, RefRW<CellOwner>>())
            {
                var ground = cell.ValueRO;
                if (ground.OccupiedByBuilding && !ground.OccupiedByWall &&
                    ZoneBounds.Contains(minimum, CellCoordinates.BuildingSide, ground.Coordinate))
                    paint.ValueRW.Value = owner;
            }
        }
    }
}

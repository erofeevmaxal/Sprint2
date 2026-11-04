using Sprint2.Affiliation;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Unity.Entities;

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
                SystemAPI.SetComponent(building, new ColorAffiliation { Color = color });
            }
        }
    }
}

using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Unity.Entities;

namespace Sprint2.Arena.Zones
{
    [DisableAutoCreation]
    public partial class PermanentZoneColorSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            foreach (var (zone, point) in SystemAPI.Query<RefRO<BuildingZone>, RefRO<SpawnPoint>>().WithAll<PermanentZoneColor>())
            {
                if (point.ValueRO.Color == AffiliationColor.Neutral) continue;
                var color = point.ValueRO.Color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRW<CellOwner>>())
                    if (!cell.ValueRO.Blocked && ZoneBounds.Contains(zone.ValueRO.Minimum, zone.ValueRO.SideCells, cell.ValueRO.Coordinate))
                        owner.ValueRW.Value = color;
            }
        }
    }
}

using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.MovablePOI
{
    [DisableAutoCreation]
    public partial class MovablePaintSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            var cells = new Dictionary<int2, TerritoryOwner>();
            var entities = new Dictionary<int2, Entity>();
            var protectedCells = new HashSet<int2>();
            foreach (var (cell, owner, entity) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>().WithEntityAccess())
            {
                cells[cell.ValueRO.Coordinate] = owner.ValueRO.Value;
                entities[cell.ValueRO.Coordinate] = entity;
            }

            foreach (var (zone, point) in SystemAPI.Query<RefRO<BuildingZone>, RefRO<SpawnPoint>>().WithAll<PermanentZoneColor>())
                foreach (var coordinate in cells.Keys)
                    if (point.ValueRO.Color != AffiliationColor.Neutral &&
                        ZoneBounds.Contains(zone.ValueRO.Minimum, zone.ValueRO.SideCells, coordinate))
                        protectedCells.Add(coordinate);

            foreach (var (painterRef, pose, affiliation) in
                     SystemAPI.Query<RefRW<MovablePainter>, RefRO<LocalTransform>, RefRW<ColorAffiliation>>())
            {
                var coordinate = CellCoordinates.FromPosition(pose.ValueRO.Position.xy);
                if (!cells.TryGetValue(coordinate, out var cellColor)) continue;
                if (cellColor != TerritoryOwner.Neutral)
                    affiliation.ValueRW.Color = cellColor == TerritoryOwner.Blue ? AffiliationColor.Blue : AffiliationColor.Red;

                painterRef.ValueRW.UntilPaint -= SystemAPI.Time.DeltaTime;
                if (painterRef.ValueRO.UntilPaint > 0) continue;
                painterRef.ValueRW.UntilPaint = painterRef.ValueRO.PaintInterval;

                var color = affiliation.ValueRO.Color;
                if (color == AffiliationColor.Neutral) continue;
                var territory = color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                if (cellColor == territory || protectedCells.Contains(coordinate)) continue;

                var sources = new Dictionary<int2, List<Entity>>();
                foreach (var (source, sourceColor, sourcePose, sourceEntity) in
                         SystemAPI.Query<RefRO<PaintSource>, RefRO<ColorAffiliation>, RefRO<LocalTransform>>().WithEntityAccess())
                {
                    if (sourceColor.ValueRO.Color != color || source.ValueRO.Amount < painterRef.ValueRO.PaintCost) continue;
                    var origin = CellCoordinates.FromPosition(sourcePose.ValueRO.Position.xy);
                    if (!cells.TryGetValue(origin, out var originColor) || originColor != territory) continue;
                    if (!sources.TryGetValue(origin, out var list)) sources.Add(origin, list = new List<Entity>());
                    list.Add(sourceEntity);
                }

                var selected = PaintConnection.FindSource(coordinate, territory, cells, sources);
                if (selected == Entity.Null) continue;

                var supply = EntityManager.GetComponentData<PaintSource>(selected);
                supply.Amount -= painterRef.ValueRO.PaintCost;
                EntityManager.SetComponentData(selected, supply);
                EntityManager.SetComponentData(entities[coordinate], new CellOwner { Value = territory });
                cells[coordinate] = territory;
            }
        }
    }
}

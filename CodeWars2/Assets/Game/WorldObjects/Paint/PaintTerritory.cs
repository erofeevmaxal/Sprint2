using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Paint
{
    internal sealed class PaintTerritory
    {
        private readonly EntityManager manager;
        private readonly Dictionary<int2, Entity> entities;
        private HashSet<int2> protectedCells;
        public Dictionary<int2, TerritoryOwner> Colors { get; }

        public PaintTerritory(EntityManager manager)
        {
            this.manager = manager;
            using var query = manager.CreateEntityQuery(typeof(ArenaCell), typeof(CellOwner));
            using var cells = query.ToComponentDataArray<ArenaCell>(Allocator.Temp);
            using var owners = query.ToComponentDataArray<CellOwner>(Allocator.Temp);
            using var cellEntities = query.ToEntityArray(Allocator.Temp);
            Colors = new Dictionary<int2, TerritoryOwner>(cells.Length);
            entities = new Dictionary<int2, Entity>(cells.Length);

            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].Blocked) continue;
                var coordinate = cells[i].Coordinate;
                Colors[coordinate] = owners[i].Value;
                entities[coordinate] = cellEntities[i];
            }
        }

        public bool CanPaint(int2 coordinate, TerritoryOwner color)
        {
            if (!Colors.TryGetValue(coordinate, out var current) || current == color) return false;
            protectedCells ??= ReadProtectedCells();
            return !protectedCells.Contains(coordinate);
        }

        public void Apply(int2 coordinate, TerritoryOwner color)
        {
            manager.SetComponentData(entities[coordinate], new CellOwner { Value = color });
            Colors[coordinate] = color;
        }

        private HashSet<int2> ReadProtectedCells()
        {
            using var query = manager.CreateEntityQuery(typeof(BuildingZone), typeof(SpawnPoint), typeof(PermanentZoneColor));
            using var zones = query.ToComponentDataArray<BuildingZone>(Allocator.Temp);
            using var points = query.ToComponentDataArray<SpawnPoint>(Allocator.Temp);
            var cells = new HashSet<int2>();

            for (int i = 0; i < zones.Length; i++)
            {
                if (points[i].Color == AffiliationColor.Neutral) continue;
                var zone = zones[i];
                foreach (var coordinate in Colors.Keys)
                    if (ZoneBounds.Contains(zone.Minimum, zone.SideCells, coordinate))
                        cells.Add(coordinate);
            }

            return cells;
        }
    }
}

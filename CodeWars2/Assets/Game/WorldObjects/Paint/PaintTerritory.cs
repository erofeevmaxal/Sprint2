using System.Collections.Generic;
using Sprint2.Arena.Cells;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Paint
{
    internal sealed class PaintTerritory
    {
        private readonly EntityManager manager;
        private readonly Dictionary<int2, Entity> entities = new();
        private int? cellOrder;
        public Dictionary<int2, TerritoryOwner> Colors { get; } = new();

        public PaintTerritory(EntityManager manager)
        {
            this.manager = manager;
            using var query = manager.CreateEntityQuery(ComponentType.ReadOnly<ArenaCell>(), ComponentType.ReadOnly<CellOwner>());
            Refresh(query);
        }

        public void Refresh(EntityQuery query)
        {
            using var cells = query.ToComponentDataArray<ArenaCell>(Allocator.Temp);
            using var owners = query.ToComponentDataArray<CellOwner>(Allocator.Temp);

            // Coordinates are baked. Occupancy and ownership can change between ticks.
            int order = query.GetCombinedComponentOrderVersion(false);
            if (cellOrder != order)
            {
                cellOrder = order;
                using var cellEntities = query.ToEntityArray(Allocator.Temp);
                entities.Clear();
                entities.EnsureCapacity(cells.Length);
                Colors.EnsureCapacity(cells.Length);
                for (int i = 0; i < cells.Length; i++)
                    entities[cells[i].Coordinate] = cellEntities[i];
            }

            Colors.Clear();
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].Blocked) continue;
                Colors[cells[i].Coordinate] = owners[i].Value;
            }
        }

        public bool CanPaint(int2 coordinate, TerritoryOwner color)
        {
            return Colors.TryGetValue(coordinate, out var current) && current != color;
        }

        public void Apply(int2 coordinate, TerritoryOwner color)
        {
            manager.SetComponentData(entities[coordinate], new CellOwner { Value = color });
            Colors[coordinate] = color;
        }

        public void PaintImpact(int2 center, int radius, TerritoryOwner color)
        {
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                var coordinate = center + new int2(x, y);
                if (CanPaint(coordinate, color)) Apply(coordinate, color);
            }
        }

    }
}

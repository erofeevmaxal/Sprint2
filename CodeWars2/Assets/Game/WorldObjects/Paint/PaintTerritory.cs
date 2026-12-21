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
        private readonly Dictionary<int2, int> indices = new();
        private Entity[] entities;
        private (TerritoryOwner Color, bool Blocked)[] previous;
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
            bool rebuild = cellOrder != order;
            if (rebuild)
            {
                cellOrder = order;
                using var cellEntities = query.ToEntityArray(Allocator.Temp);
                entities = cellEntities.ToArray();
                previous = new (TerritoryOwner, bool)[cells.Length];
                indices.Clear();
                indices.EnsureCapacity(cells.Length);
                Colors.Clear();
                Colors.EnsureCapacity(cells.Length);
                for (int i = 0; i < cells.Length; i++)
                    indices[cells[i].Coordinate] = i;
            }

            for (int i = 0; i < cells.Length; i++)
            {
                var cell = cells[i];
                var color = owners[i].Value;
                if (!rebuild && previous[i].Color == color && previous[i].Blocked == cell.Blocked) continue;
                previous[i] = (color, cell.Blocked);
                if (cell.Blocked) Colors.Remove(cell.Coordinate);
                else Colors[cell.Coordinate] = color;
            }
        }

        public bool CanPaint(int2 coordinate, TerritoryOwner color)
        {
            return Colors.TryGetValue(coordinate, out var current) && current != color;
        }

        public void Apply(int2 coordinate, TerritoryOwner color)
        {
            int index = indices[coordinate];
            manager.SetComponentData(entities[index], new CellOwner { Value = color });
            previous[index].Color = color;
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

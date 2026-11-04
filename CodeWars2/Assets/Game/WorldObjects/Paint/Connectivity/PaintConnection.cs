using System.Collections.Generic;
using Sprint2.Arena.Cells;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Paint
{
    public static class PaintConnection
    {
        private static readonly int2[] Neighbors = { new int2(1, 0), new int2(-1, 0), new int2(0, 1), new int2(0, -1) };

        // Start at the target cell, then enter only cells already painted in this color.
        // This lets the painter extend a connected trail into the cell it just entered.
        public static Entity FindSource(int2 target, TerritoryOwner color, Dictionary<int2, TerritoryOwner> cells,
            Dictionary<int2, List<Entity>> sources)
        {
            var visited = new HashSet<int2> { target };
            var queue = new Queue<int2>();
            queue.Enqueue(target);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (sources.TryGetValue(current, out var candidates) && candidates.Count > 0)
                    return candidates[0];

                foreach (var offset in Neighbors)
                {
                    var next = current + offset;
                    if (!visited.Contains(next) && cells.TryGetValue(next, out var owner) && owner == color)
                    {
                        visited.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }
            return Entity.Null;
        }
    }
}

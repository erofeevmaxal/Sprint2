using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Paint
{
    public static class PaintConnection
    {
        private static readonly int2[] Neighbors = { new int2(1, 0), new int2(-1, 0), new int2(0, 1), new int2(0, -1) };

        internal static Entity FindAvailableSource(EntityManager manager, int2 target, AffiliationColor color,
            Dictionary<int2, TerritoryOwner> cells, float minimumPaint)
        {
            var territory = color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
            var sources = Sources(manager, color, territory, cells, minimumPaint);
            return sources.Count == 0 ? Entity.Null : FindSource(target, territory, cells, sources);
        }

        internal static HashSet<int2> ConnectedCells(EntityManager manager, AffiliationColor color,
            TerritoryOwner territory, Dictionary<int2, TerritoryOwner> cells)
        {
            var sources = Sources(manager, color, territory, cells, 0);
            var visited = new HashSet<int2>(sources.Keys);
            var queue = new Queue<int2>(sources.Keys);
            while (queue.Count > 0) VisitNeighbors(queue.Dequeue(), territory, cells, visited, queue);
            return visited;
        }

        private static Dictionary<int2, List<Entity>> Sources(EntityManager manager, AffiliationColor color,
            TerritoryOwner territory, Dictionary<int2, TerritoryOwner> cells, float minimumPaint)
        {
            using var query = manager.CreateEntityQuery(typeof(PaintSource), typeof(ColorAffiliation), typeof(LocalTransform));
            using var entities = query.ToEntityArray(Allocator.Temp);
            var sources = new Dictionary<int2, List<Entity>>();

            foreach (var entity in entities)
            {
                if (manager.GetComponentData<ColorAffiliation>(entity).Color != color) continue;
                var source = manager.GetComponentData<PaintSource>(entity);
                if (source.Amount < minimumPaint) continue;

                var origin = CellCoordinates.FromPosition(manager.GetComponentData<LocalTransform>(entity).Position.xy);
                if (!cells.TryGetValue(origin, out var owner) || owner != territory) continue;
                if (!sources.TryGetValue(origin, out var candidates))
                    sources.Add(origin, candidates = new List<Entity>());
                candidates.Add(entity);
            }

            return sources;
        }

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

                VisitNeighbors(current, color, cells, visited, queue);
            }
            return Entity.Null;
        }

        private static void VisitNeighbors(int2 current, TerritoryOwner color, Dictionary<int2, TerritoryOwner> cells,
            HashSet<int2> visited, Queue<int2> queue)
        {
            foreach (var offset in Neighbors)
            {
                var next = current + offset;
                if (cells.TryGetValue(next, out var owner) && owner == color && visited.Add(next)) queue.Enqueue(next);
            }
        }
    }
}

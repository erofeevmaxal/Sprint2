using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Paint
{
    public static class PaintConnection
    {
        private static readonly int2[] Neighbors =
        {
            new int2(1, 0), new int2(-1, 0), new int2(0, 1), new int2(0, -1),
            new int2(1, 1), new int2(-1, 1), new int2(1, -1), new int2(-1, -1)
        };

        internal static Entity FindAvailableSource(EntityManager manager, int2 target, AffiliationColor color,
            Dictionary<int2, TerritoryOwner> cells, float minimumPaint, int targetSide = 1)
        {
            var territory = color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
            var sources = Sources(manager, color, territory, cells, minimumPaint);
            return sources.Count == 0 ? Entity.Null : FindSource(target, territory, cells, sources, targetSide);
        }

        internal static HashSet<int2> ConnectedCells(EntityManager manager, AffiliationColor color,
            TerritoryOwner territory, Dictionary<int2, TerritoryOwner> cells, float minimumPaint = 0)
        {
            var sources = Sources(manager, color, territory, cells, minimumPaint);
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
            var sourceZones = SourceZones(manager);
            var sources = new Dictionary<int2, List<Entity>>();

            foreach (var entity in entities)
            {
                if (manager.GetComponentData<ColorAffiliation>(entity).Color != color) continue;
                var source = manager.GetComponentData<PaintSource>(entity);
                if (source.Amount < minimumPaint) continue;

                if (sourceZones.TryGetValue(entity, out var zone))
                {
                    for (int y = 0; y < zone.SideCells; y++)
                    for (int x = 0; x < zone.SideCells; x++)
                        AddSource(zone.Minimum + new int2(x, y), entity);
                }
                else
                {
                    var origin = CellCoordinates.FromPosition(manager.GetComponentData<LocalTransform>(entity).Position.xy);
                    AddSource(origin, entity);
                }
            }

            return sources;

            void AddSource(int2 cell, Entity entity)
            {
                if (!cells.TryGetValue(cell, out var owner) || owner != territory) return;
                if (!sources.TryGetValue(cell, out var candidates))
                    sources.Add(cell, candidates = new List<Entity>());
                candidates.Add(entity);
            }
        }

        private static Dictionary<Entity, BuildingZone> SourceZones(EntityManager manager)
        {
            using var query = manager.CreateEntityQuery(typeof(SpawnPoint), typeof(BuildingZone));
            using var points = query.ToComponentDataArray<SpawnPoint>(Allocator.Temp);
            using var zones = query.ToComponentDataArray<BuildingZone>(Allocator.Temp);
            var sourceZones = new Dictionary<Entity, BuildingZone>();

            for (int i = 0; i < points.Length; i++)
            {
                var point = points[i];
                if (point.SpawnedEntity != Entity.Null && manager.HasComponent<PaintSource>(point.SpawnedEntity))
                    sourceZones[point.SpawnedEntity] = zones[i];
            }

            return sourceZones;
        }

        // Start at the target footprint, then enter only cells already painted in this color.
        public static Entity FindSource(int2 target, TerritoryOwner color, Dictionary<int2, TerritoryOwner> cells,
            Dictionary<int2, List<Entity>> sources, int targetSide = 1)
        {
            var visited = new HashSet<int2>();
            var queue = new Queue<int2>();
            for (int y = 0; y < targetSide; y++)
            for (int x = 0; x < targetSide; x++)
            {
                var cell = target + new int2(x, y);
                visited.Add(cell);
                queue.Enqueue(cell);
            }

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

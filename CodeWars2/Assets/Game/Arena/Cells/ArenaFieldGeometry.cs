using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Arena.Cells
{
    internal static class ArenaFieldGeometry
    {
        internal static bool Contains(EntityManager manager, float2 location)
        {
            var cell = CellCoordinates.FromPosition(location);
            using var query = manager.CreateEntityQuery(typeof(ArenaCell));
            using var cells = query.ToComponentDataArray<ArenaCell>(Allocator.Temp);
            foreach (var candidate in cells)
                if (math.all(candidate.Coordinate == cell)) return !IntersectsWall(manager, location, location);
            return false;
        }

        internal static bool IntersectsWall(EntityManager manager, float2 minimum, float2 maximum)
        {
            using var query = manager.CreateEntityQuery(typeof(ArenaWallTriangle));
            using var walls = query.ToEntityArray(Allocator.Temp);
            var center = (minimum + maximum) * 0.5f;
            var extent = (maximum - minimum) * 0.5f;
            foreach (var entity in walls)
                foreach (var triangle in manager.GetBuffer<ArenaWallTriangle>(entity, true))
                    if (Overlaps(triangle, center, extent)) return true;
            return false;
        }

        internal static bool OverlapsCell(ArenaWallTriangle triangle, int2 coordinate)
        {
            // A wall that only touches the cell boundary leaves that cell available.
            return Overlaps(triangle, CellCoordinates.Center(coordinate), new float2(0.4999f));
        }

        internal static bool ContainsPoint(ArenaWallTriangle triangle, float2 point)
            => Overlaps(triangle, point, float2.zero);

        internal static bool OverlapsCircle(ArenaWallTriangle triangle, float2 center, float radius)
        {
            var a = triangle.A - center;
            var b = triangle.B - center;
            var c = triangle.C - center;
            if (math.any(math.max(a, math.max(b, c)) <= -radius) ||
                math.any(math.min(a, math.min(b, c)) >= radius)) return false;

            float squared = radius * radius;
            return ContainsPoint(triangle, center) || EdgeDistanceSq(a, b) < squared ||
                EdgeDistanceSq(b, c) < squared || EdgeDistanceSq(c, a) < squared;
        }

        private static float EdgeDistanceSq(float2 start, float2 end)
        {
            var edge = end - start;
            float fraction = math.saturate(-math.dot(start, edge) / math.max(math.lengthsq(edge), 1e-12f));
            return math.lengthsq(start + edge * fraction);
        }

        private static bool Overlaps(ArenaWallTriangle triangle, float2 center, float2 extent)
            => Overlaps(triangle.A - center, triangle.B - center, triangle.C - center, extent);

        private static bool Overlaps(float2 a, float2 b, float2 c, float2 extent)
        {
            if (math.any(math.max(a, math.max(b, c)) < -extent)
                || math.any(math.min(a, math.min(b, c)) > extent)) return false;
            return !Separates(a, b, c, extent) && !Separates(b, c, a, extent) && !Separates(c, a, b, extent);
        }

        private static bool Separates(float2 a, float2 b, float2 c, float2 extent)
        {
            var normal = new float2(a.y - b.y, b.x - a.x);
            float edge = math.dot(normal, a);
            float opposite = math.dot(normal, c);
            float radius = math.dot(math.abs(normal), extent);
            return math.min(edge, opposite) > radius || math.max(edge, opposite) < -radius;
        }
    }
}

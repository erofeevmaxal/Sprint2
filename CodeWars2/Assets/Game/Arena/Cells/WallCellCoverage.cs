using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;

namespace Sprint2.Arena.Cells
{
    internal sealed class WallCellCoverage
    {
        private const float AreaTolerance = 0.00001f;
        private List<FixedList512Bytes<float2>> uncovered = new();
        private List<FixedList512Bytes<float2>> next = new();

        internal bool IsCovered(int2 coordinate, NativeParallelMultiHashMap<int2, ArenaWallTriangle> triangles)
        {
            if (!triangles.TryGetFirstValue(coordinate, out var triangle, out var iterator)) return false;

            uncovered.Clear();
            uncovered.Add(new FixedList512Bytes<float2>
            {
                new float2(0, 0), new float2(1, 0), new float2(1, 1), new float2(0, 1)
            });

            do
            {
                float2 a = triangle.A - coordinate;
                float2 b = triangle.B - coordinate;
                float2 c = triangle.C - coordinate;
                if (Cross(b - a, c - a) < 0) (b, c) = (c, b);

                next.Clear();
                foreach (var polygon in uncovered) Subtract(polygon, a, b, c);
                if (next.Count == 0) return true;
                (uncovered, next) = (next, uncovered);
            } while (triangles.TryGetNextValue(out triangle, ref iterator));

            return false;
        }

        private void Subtract(in FixedList512Bytes<float2> polygon, float2 a, float2 b, float2 c)
        {
            int start = next.Count;
            var inside = Clip(polygon, a, b);
            if (inside.Length >= 3) inside = Clip(inside, b, c);
            if (inside.Length >= 3) inside = Clip(inside, c, a);
            if (HasArea(inside)) return;

            // If the triangle missed this piece, keep it intact instead of accumulating subdivisions.
            next.RemoveRange(start, next.Count - start);
            next.Add(polygon);
        }

        // The outside fragment survives. Only the inside fragment can still be covered by the triangle.
        private FixedList512Bytes<float2> Clip(in FixedList512Bytes<float2> polygon, float2 a, float2 b)
        {
            var inside = new FixedList512Bytes<float2>();
            var outside = new FixedList512Bytes<float2>();
            var direction = b - a;
            var previous = polygon[polygon.Length - 1];
            float previousSide = Cross(direction, previous - a);
            foreach (var vertex in polygon)
            {
                float side = Cross(direction, vertex - a);
                if (side * previousSide < 0)
                {
                    var intersection = math.lerp(previous, vertex, previousSide / (previousSide - side));
                    inside.Add(intersection);
                    outside.Add(intersection);
                }
                if (side >= 0) inside.Add(vertex);
                if (side <= 0) outside.Add(vertex);
                previous = vertex;
                previousSide = side;
            }

            if (HasArea(outside)) next.Add(outside);
            return inside;
        }

        private static bool HasArea(in FixedList512Bytes<float2> polygon)
        {
            float twiceArea = 0;
            for (int i = 1; i + 1 < polygon.Length; i++)
                twiceArea += Cross(polygon[i] - polygon[0], polygon[i + 1] - polygon[0]);
            return twiceArea > AreaTolerance * 2;
        }

        private static float Cross(float2 a, float2 b) => math.determinant(new float2x2(a, b));
    }
}

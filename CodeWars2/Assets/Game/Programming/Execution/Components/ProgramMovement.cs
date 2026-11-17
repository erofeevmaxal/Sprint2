using System.Collections.Generic;
using Sprint2.Arena.Cells;
using Sprint2.Robots.Navigation;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Programming.Execution
{
    internal sealed class ProgramMovement
    {
        internal readonly List<float2> Points = new List<float2>();
        internal int Next;
        internal bool ReachedCell;
        internal bool Navigating;
        internal bool BodyRunning;
        internal double NextActionAt = double.NaN;

        internal ProgramMovement() { }

        internal ProgramMovement(EntityManager manager, float2 minimum, float2 maximum)
        {
            using var query = manager.CreateEntityQuery(typeof(ArenaCell));
            using var cells = query.ToComponentDataArray<ArenaCell>(Allocator.Temp);
            var coordinates = new List<int2>();
            foreach (var cell in cells)
            {
                var center = CellCoordinates.Center(cell.Coordinate);
                if (!cell.Blocked && math.all(center >= minimum) && math.all(center < maximum))
                    coordinates.Add(cell.Coordinate);
            }

            var first = (int2)math.ceil(minimum - 0.5f);
            var last = (int2)math.ceil(maximum - 0.5f) - 1;
            coordinates.Sort((left, right) =>
            {
                var a = SpiralOrder(left, first, last);
                var b = SpiralOrder(right, first, last);
                int ring = a.Ring.CompareTo(b.Ring);
                return ring != 0 ? ring : a.Offset.CompareTo(b.Offset);
            });

            foreach (var cell in coordinates)
                if (CellNavigationTarget.TryGetPoint(cell, out var point)) Points.Add(point);
        }

        private static (int Ring, int Offset) SpiralOrder(int2 cell, int2 first, int2 last)
        {
            int ring = math.cmin(math.min(cell - first, last - cell));
            var position = cell - first - ring;
            var size = last - first - 2 * ring;

            if (position.y == 0) return (ring, position.x);
            if (position.x == size.x) return (ring, size.x + position.y);
            if (position.y == size.y) return (ring, 2 * size.x + size.y - position.x);
            return (ring, 2 * size.x + 2 * size.y - position.y);
        }
    }
}

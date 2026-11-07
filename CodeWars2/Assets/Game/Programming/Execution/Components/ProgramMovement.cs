using System.Collections.Generic;
using Sprint2.Arena.Cells;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Programming.Execution
{
    internal sealed class ProgramMovement
    {
        internal readonly List<int2> Cells = new List<int2>();
        internal int Next;
        internal bool Failed;

        internal ProgramMovement() { }

        internal ProgramMovement(EntityManager manager, float2 minimum, float2 maximum)
        {
            using var query = manager.CreateEntityQuery(typeof(ArenaCell));
            using var cells = query.ToComponentDataArray<ArenaCell>(Allocator.Temp);
            foreach (var cell in cells)
            {
                var center = CellCoordinates.Center(cell.Coordinate);
                if (math.all(center >= minimum) && math.all(center < maximum)) Cells.Add(cell.Coordinate);
            }
            int firstRow = (int)math.floor(minimum.y);
            Cells.Sort((left, right) =>
            {
                if (left.y != right.y) return left.y.CompareTo(right.y);
                return (left.y - firstRow) % 2 == 0 ? left.x.CompareTo(right.x) : right.x.CompareTo(left.x);
            });
        }
    }
}

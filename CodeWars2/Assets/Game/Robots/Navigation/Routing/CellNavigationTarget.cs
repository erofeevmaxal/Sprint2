using Sprint2.Arena.Cells;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

namespace Sprint2.Robots.Navigation
{
    internal static class CellNavigationTarget
    {
        internal const float StopDistance = 0.1f;

        public static bool TryGetPoint(int2 cell, out float2 point)
        {
            var center = CellCoordinates.Center(cell);
            if (NavMesh.SamplePosition(new Vector3(center.x, 0, center.y), out var hit, 0.7f, NavMesh.AllAreas))
            {
                point = new float2(hit.position.x, hit.position.z);
                // Keep enough room to stop inside the cell when approaching from a neighbor.
                return math.all(math.abs(point - center) < 0.36f);
            }

            point = default;
            return false;
        }
    }
}

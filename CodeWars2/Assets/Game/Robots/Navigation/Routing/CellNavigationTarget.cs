using Sprint2.Arena.Cells;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

namespace Sprint2.Robots.Navigation
{
    internal static class CellNavigationTarget
    {
        internal const float StopDistance = 0.1f;

        // A marker can sit in the clearance strip reserved for the robot around a wall.
        private const float Clearance = ArenaNavigationSettings.AgentRadius + 4 * ArenaNavigationSettings.VoxelSize;

        internal static float2 Approach(float2 marker, float distance)
        {
            if (distance >= Clearance ||
                !NavMesh.SamplePosition(new Vector3(marker.x, 0, marker.y), out var hit, Clearance, NavMesh.AllAreas))
                return marker;

            var point = new float2(hit.position.x, hit.position.z);
            return math.distance(point, marker) > distance ? point : marker;
        }

        internal static bool AtMarker(float2 origin, float2 marker, float radius)
        {
            float distance = math.distance(origin, marker);
            if (distance <= radius + NavigateIntent.ArrivalTolerance) return true;
            return distance <= Clearance + StopDistance + NavigateIntent.ArrivalTolerance &&
                math.distance(origin, Approach(marker, StopDistance)) <= StopDistance + NavigateIntent.ArrivalTolerance;
        }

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

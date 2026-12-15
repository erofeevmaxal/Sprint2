using Sprint2.Arena.Cells;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Programming
{
    internal static class MapAreaTargets
    {
        internal static bool OnField(EntityManager manager, Vector2 location) =>
            ArenaFieldGeometry.Contains(manager, new float2(location.x, location.y));

        internal static bool CrossesWall(EntityManager manager, Rect bounds) =>
            ArenaFieldGeometry.IntersectsWall(manager, new float2(bounds.xMin, bounds.yMin), new float2(bounds.xMax, bounds.yMax));
    }
}

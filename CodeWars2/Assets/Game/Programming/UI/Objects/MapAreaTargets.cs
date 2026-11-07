using System.Collections.Generic;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Programming.Model;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Programming
{
    internal sealed class MapAreaTargets
    {
        private readonly Dictionary<int, Rect> zones = new Dictionary<int, Rect>();

        internal bool TryGetZone(int id, out Rect bounds) => zones.TryGetValue(id, out bounds);

        internal void Refresh(EntityManager manager)
        {
            zones.Clear();
            using var query = manager.CreateEntityQuery(typeof(SpawnPoint), typeof(BuildingZone));
            using var points = query.ToComponentDataArray<SpawnPoint>(Allocator.Temp);
            using var areas = query.ToComponentDataArray<BuildingZone>(Allocator.Temp);
            for (int i = 0; i < areas.Length; i++)
            {
                var area = areas[i];
                if (points[i].ObjectId != 0 && area.SideCells > 0)
                    zones[points[i].ObjectId] = new Rect(area.Minimum.x, area.Minimum.y, area.SideCells, area.SideCells);
            }
        }

        internal MapReference FindZone(Vector2 location)
        {
            int id = 0;
            float best = float.MaxValue;
            foreach (var pair in zones)
            {
                if (!pair.Value.Contains(location)) continue;
                float distance = (pair.Value.center - location).sqrMagnitude;
                if (distance > best || (distance == best && pair.Key >= id)) continue;

                best = distance;
                id = pair.Key;
            }
            return id == 0 ? default : new MapReference(MapReferenceKind.Zone, id);
        }

        internal static bool OnField(EntityManager manager, Vector2 location) =>
            ArenaFieldGeometry.Contains(manager, new float2(location.x, location.y));

        internal static bool CrossesWall(EntityManager manager, Rect bounds) =>
            ArenaFieldGeometry.IntersectsWall(manager, new float2(bounds.xMin, bounds.yMin), new float2(bounds.xMax, bounds.yMax));
    }
}

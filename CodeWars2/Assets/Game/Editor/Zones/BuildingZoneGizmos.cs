using Sprint2.Arena.Zones;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Presentation.Arena;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Sprint2.Editor
{
    public static class BuildingZoneGizmos
    {
        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void Draw(BuildingZoneAuthoring zone, GizmoType type)
        {
            if (zone.Config == null || zone.Border != null) return;

            int side = zone.Config.SideCells;
            var position = ArenaPlacement.Snap(zone.transform.position, ArenaPlacement.Side(zone.GetComponent<SpawnPointAuthoring>().Type));
            var minimum = ZoneBounds.Minimum(new float2(position.x, position.y), side);
            float outset = ZoneBounds.BorderOutset;
            var a = new Vector3(minimum.x - outset, minimum.y - outset, ArenaRenderOrder.ZoneDepth);
            float width = side + outset * 2;
            var b = a + Vector3.up * width;
            var c = b + Vector3.right * width;
            var d = a + Vector3.right * width;
            using (new Handles.DrawingScope(Color.white))
            {
                Handles.DrawAAPolyLine(3, a, b, c, d, a);
            }
        }
    }
}

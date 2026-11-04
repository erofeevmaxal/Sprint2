using Sprint2.Arena.Zones;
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
            if (zone.Config == null) return;

            int side = zone.Config.SideCells;
            var position = zone.transform.position;
            var minimum = ZoneBounds.Minimum(new float2(position.x, position.y), side);
            var a = new Vector3(minimum.x, minimum.y, -0.15f);
            var b = a + Vector3.up * side;
            var c = b + Vector3.right * side;
            var d = a + Vector3.right * side;
            using (new Handles.DrawingScope(Color.white))
            {
                Handles.DrawAAPolyLine(3, a, b, c, d, a);
            }
        }
    }
}

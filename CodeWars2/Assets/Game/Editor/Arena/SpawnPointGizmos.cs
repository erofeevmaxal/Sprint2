using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sprint2.Editor
{
    public static class SpawnPointGizmos
    {
        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected | GizmoType.Pickable)]
        private static void Draw(SpawnPointAuthoring point, GizmoType gizmoType)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode
                || Camera.current == null || Camera.current.cameraType != CameraType.SceneView)
                return;

            var color = point.Type == WorldObjectType.PlayerBase
                ? (point.Color == AffiliationColor.Blue ? new Color(0.3f, 0.6f, 1) : new Color(1, 0.35f, 0.4f))
                : new Color(1, 0.85f, 0.2f);
            var position = point.transform.position;
            Quaternion rotation = SpawnOrientation.FaceCenter(position);
            var previousDepth = Handles.zTest;
            Handles.zTest = CompareFunction.Always;

            using (new Handles.DrawingScope(color))
            {
                int side = ArenaPlacement.Side(point.Type);
                Handles.DrawWireCube(position, new Vector3(side, side, 0));
                Handles.DrawLine(position - Vector3.right * 0.25f, position + Vector3.right * 0.25f, 2);
                Handles.DrawLine(position - Vector3.up * 0.25f, position + Vector3.up * 0.25f, 2);
                Handles.DrawLine(position, position + rotation * Vector3.down, 2);
                Handles.Label(position + Vector3.up * 1.2f, point.name + "\n" + point.Type);
            }

            // Pickable gizmo geometry lets the point be selected directly in Scene View.
            var previousColor = Gizmos.color;
            Gizmos.color = color;
            Gizmos.DrawWireCube(position, new Vector3(0.3f, 0.3f, 0.1f));
            Gizmos.color = previousColor;
            Handles.zTest = previousDepth;
        }
    }
}

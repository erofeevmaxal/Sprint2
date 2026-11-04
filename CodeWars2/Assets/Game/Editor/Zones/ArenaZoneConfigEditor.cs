using Sprint2.Arena.Zones;
using UnityEditor;

namespace Sprint2.Editor
{
    [CustomEditor(typeof(ArenaZoneConfig))]
    public sealed class ArenaZoneConfigEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (!EditorGUI.EndChangeCheck()) return;

            var config = (ArenaZoneConfig)target;
            if (config.BorderMesh != null) Undo.RecordObject(config.BorderMesh, "Change zone border");
            ZoneBorderMesh.Update(config);
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
    }
}

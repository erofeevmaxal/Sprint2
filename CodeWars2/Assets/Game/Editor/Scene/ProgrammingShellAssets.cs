using Sprint2.Programming;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    internal static class ProgrammingShellAssets
    {
        private const string PrefabPath = "Assets/Game/Prefabs/ProgrammingShell.prefab";

        public static GameObject Create()
        {
            var root = new GameObject("ProgrammingShell", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(ProgrammingMenu), typeof(MatchViewLayout));

            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(900, 800);
            scaler.matchWidthOrHeight = 0.5f;

            var editorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingEditor.prefab");
            var editor = (GameObject)PrefabUtility.InstantiatePrefab(editorPrefab, root.transform);
            var menu = root.GetComponent<ProgrammingMenu>();
            menu.Editor = editor.GetComponent<NativeProgrammingEditor>();

            var handle = MenuAssets.Box("EditorSplitter", root.transform, new Vector2(24, 0),
                Vector2.zero, Color.clear);
            handle.anchorMin = new Vector2(MatchViewLayout.EditorWidth, 0);
            handle.anchorMax = new Vector2(MatchViewLayout.EditorWidth, 1);

            var line = MenuAssets.Box("Line", handle, new Vector2(3, 0), Vector2.zero,
                new Color(0.24f, 0.33f, 0.45f));
            line.anchorMin = new Vector2(0.5f, 0);
            line.anchorMax = new Vector2(0.5f, 1);
            line.GetComponent<Image>().raycastTarget = false;

            menu.Splitter = handle.gameObject.AddComponent<ProgrammingSplitter>();
            menu.Splitter.EditorPanel = (RectTransform)editor.transform;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}

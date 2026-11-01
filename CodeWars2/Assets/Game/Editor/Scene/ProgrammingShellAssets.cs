using Sprint2.Programming;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    internal static class ProgrammingShellAssets
    {
        internal const string PrefabPath = "Assets/Game/Prefabs/ProgrammingShell.prefab";

        public static GameObject Create()
        {
            var root = new GameObject("ProgrammingShell", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(ProgrammingMenu), typeof(MatchViewLayout));

            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().pixelPerfect = true;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 800);
            scaler.matchWidthOrHeight = 0.5f;

            var content = Rect("Content", root.transform);
            Fill(content, 64);
            content.gameObject.AddComponent<RectMask2D>();
            var simulation = Box("Simulation", content, Background);
            Fill(simulation.rectTransform);
            simulation.rectTransform.anchorMin = new Vector2(MatchViewLayout.EditorWidth, 0);
            root.GetComponent<MatchViewLayout>().SimulationPanel = simulation.rectTransform;
            ArenaViewportAssets.Create(simulation.transform);

            var editorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingEditor.prefab");
            var editor = (GameObject)PrefabUtility.InstantiatePrefab(editorPrefab, content);
            var menu = root.GetComponent<ProgrammingMenu>();
            menu.Editor = editor.GetComponent<NativeProgrammingEditor>();

            var handle = Box("EditorSplitter", content, Panel);
            handle.rectTransform.anchorMin = new Vector2(MatchViewLayout.EditorWidth, 0);
            handle.rectTransform.anchorMax = new Vector2(MatchViewLayout.EditorWidth, 1);
            handle.rectTransform.sizeDelta = new Vector2(12, 0);
            handle.rectTransform.anchoredPosition = Vector2.zero;
            var line = Box("Line", handle.transform, Line);
            line.rectTransform.anchorMin = new Vector2(0.5f, 0);
            line.rectTransform.anchorMax = new Vector2(0.5f, 1);
            line.rectTransform.sizeDelta = new Vector2(1, 0);
            line.rectTransform.anchoredPosition = Vector2.zero;
            line.raycastTarget = false;
            var grip = Box("Grip", handle.transform, Muted);
            grip.rectTransform.sizeDelta = new Vector2(3, 28);
            grip.rectTransform.anchoredPosition = Vector2.zero;
            grip.raycastTarget = false;

            menu.Splitter = handle.gameObject.AddComponent<ProgrammingSplitter>();
            menu.Splitter.EditorPanel = (RectTransform)editor.transform;

            Header(root.transform, menu);
            MatchControlsAssets.Apply(root);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void Header(Transform parent, ProgrammingMenu menu)
        {
            var header = Box("Header", parent, Panel);
            Top(header.rectTransform, 0, 1, 0, 64);
            header.rectTransform.offsetMin = new Vector2(0, -64);
            header.rectTransform.offsetMax = Vector2.zero;
            var title = MenuAssets.Label("Title", header.transform, "Paints", 24,
                new Vector2(120, 40), Vector2.zero, Ink);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0, 0.5f);
            title.rectTransform.anchoredPosition = new Vector2(76, 0);
            title.alignment = TextAnchor.MiddleLeft;

            var views = Rect("ViewModes", header.transform);
            views.anchorMin = views.anchorMax = new Vector2(1, 0.5f);
            views.sizeDelta = new Vector2(408, 40);
            views.anchoredPosition = new Vector2(-224, 0);
            menu.CodeButton = Mode("Code", "Код", views, -164, 80);
            menu.SplitButton = Mode("Split", "Код + симуляция", views, -28, 184);
            menu.SimulationButton = Mode("Simulation", "Симуляция", views, 136, 136);
            menu.SelectedColor = Accent;
            menu.IdleColor = Background;
            menu.SelectedTextColor = AccentInk;
            menu.IdleTextColor = Muted;
            menu.SplitButton.image.color = Accent;
            menu.SplitButton.GetComponentInChildren<Text>().color = AccentInk;
        }

        private static Button Mode(string name, string caption, Transform parent, float x, float width)
        {
            var button = Button(name, parent, caption);
            var rect = (RectTransform)button.transform;
            rect.sizeDelta = new Vector2(width, 40);
            rect.anchoredPosition = new Vector2(x, 0);
            button.image.color = Background;
            button.GetComponentInChildren<Text>().color = Muted;
            return button;
        }
    }
}

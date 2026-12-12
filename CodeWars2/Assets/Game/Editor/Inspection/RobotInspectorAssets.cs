using System.IO;
using Sprint2.Presentation.Simulation;
using Sprint2.Presentation.Simulation.Inspection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static partial class RobotInspectorAssets
    {
        public const string PanelPath = "Assets/Game/Presentation/Simulation/Inspection/Prefabs/RobotInspectorPanel.prefab";

        [MenuItem("Sprint2/Prepare Robot Inspector")]
        public static void Apply()
        {
            CreatePanel();
            var shell = PrefabUtility.LoadPrefabContents(ProgrammingShellAssets.PrefabPath);
            try
            {
                ConfigureShell(shell);
                PrefabUtility.SaveAsPrefabAsset(shell, ProgrammingShellAssets.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(shell); }
            AssetDatabase.SaveAssets();
            Debug.Log("Saved robot inspector is connected to ProgrammingShell.");
        }

        internal static void ConfigureShell(GameObject root)
        {
            var controls = root.GetComponent<MatchControlsView>();
            var simulation = root.transform.Find("Content/Simulation");
            var panel = simulation.GetComponentInChildren<RobotInspectorPanel>(true);
            if (panel == null)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath);
                if (asset == null) asset = CreatePanel();
                panel = ((GameObject)PrefabUtility.InstantiatePrefab(asset, simulation))
                    .GetComponent<RobotInspectorPanel>();
            }
            panel.Rect.anchorMin = panel.Rect.anchorMax = Vector2.one;
            panel.Rect.pivot = Vector2.one;
            panel.Rect.anchoredPosition = new Vector2(-12, -112);
            panel.ApplyLayout(320, 400);
            panel.transform.SetAsLastSibling();
            panel.gameObject.SetActive(false);
            controls.InspectorPanel = panel;

            ConfigureHint(root);
        }

        internal static void ConfigureHint(GameObject root)
        {
            var controls = root.GetComponent<MatchControlsView>();
            var simulation = root.transform.Find("Content/Simulation");
            var existingFrame = simulation.Find("RobotInspectorHintFrame");
            var frame = existingFrame != null ? existingFrame.GetComponent<Image>()
                : ProgrammingUiStyle.Box("RobotInspectorHintFrame", simulation, ProgrammingUiStyle.Panel);
            frame.color = ProgrammingUiStyle.Panel;
            frame.sprite = ProgrammingUiStyle.Rounded;
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;
            var border = frame.GetComponent<Outline>();
            if (border == null) border = frame.gameObject.AddComponent<Outline>();
            border.effectColor = ProgrammingUiStyle.Line;
            border.effectDistance = new Vector2(1, -1);

            var existing = frame.transform.Find("RobotInspectorHint") ?? simulation.Find("RobotInspectorHint");
            var hint = existing != null ? existing.GetComponent<Text>()
                : Label("RobotInspectorHint", frame.transform,
                    "Нажми на робота — покажем действия", 11, ProgrammingUiStyle.Ink);
            hint.transform.SetParent(frame.transform, false);
            hint.color = ProgrammingUiStyle.Ink;
            hint.text = "Нажми на робота — покажем действия";
            hint.fontSize = 11;
            hint.resizeTextForBestFit = true;
            hint.resizeTextMinSize = 9;
            hint.resizeTextMaxSize = 11;
            hint.verticalOverflow = VerticalWrapMode.Truncate;
            hint.alignment = TextAnchor.MiddleCenter;
            hint.raycastTarget = false;
            ProgrammingUiStyle.Fill(hint.rectTransform);
            hint.rectTransform.offsetMin = new Vector2(8, 4);
            hint.rectTransform.offsetMax = new Vector2(-8, -4);

            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(0.5f, 0);
            frame.rectTransform.pivot = new Vector2(0.5f, 0);
            frame.rectTransform.anchoredPosition = new Vector2(0, 112);
            frame.rectTransform.sizeDelta = new Vector2(320, 28);
            frame.gameObject.SetActive(true);
            hint.gameObject.SetActive(true);
            controls.InspectorHint = hint;
        }

        private static GameObject SavePanel(GameObject root)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PanelPath));
            root.SetActive(false);
            try { return PrefabUtility.SaveAsPrefabAsset(root, PanelPath); }
            finally { Object.DestroyImmediate(root); }
        }
    }
}

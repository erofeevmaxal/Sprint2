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

            var existing = simulation.Find("RobotInspectorHint");
            var hint = existing != null ? existing.GetComponent<Text>()
                : Label("RobotInspectorHint", simulation,
                    "Нажми на своего робота — покажем, что он делает", 12, ProgrammingUiStyle.Muted);
            hint.alignment = TextAnchor.MiddleCenter;
            hint.rectTransform.anchorMin = new Vector2(0, 1);
            hint.rectTransform.anchorMax = Vector2.one;
            hint.rectTransform.pivot = new Vector2(0.5f, 1);
            hint.rectTransform.offsetMin = new Vector2(12, -146);
            hint.rectTransform.offsetMax = new Vector2(-12, -112);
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

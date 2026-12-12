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
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MatchViewLayout));

            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().pixelPerfect = true;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 800);
            scaler.matchWidthOrHeight = 0.5f;

            var content = Rect("Content", root.transform);
            Fill(content);
            content.gameObject.AddComponent<RectMask2D>();
            var simulation = Box("Simulation", content, Background);
            Fill(simulation.rectTransform);
            root.GetComponent<MatchViewLayout>().SimulationPanel = simulation.rectTransform;
            ArenaViewportAssets.Create(simulation.transform);

            MatchControlsAssets.Apply(root);
            TerritoryScoreAssets.Apply(root);
            TutorialAssets.ConfigureShell(root);
            BlockHelpAssets.ConfigureShell(root);
            RobotInspectorAssets.ConfigureShell(root);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}

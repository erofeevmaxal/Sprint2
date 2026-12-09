using System.IO;
using Sprint2.Presentation.Simulation;
using Sprint2.Presentation.Tutorial;
using Sprint2.Programming;
using Sprint2.Programming.Help;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static partial class BlockHelpAssets
    {
        public const string PanelPath = "Assets/Game/Programming/Help/Prefabs/HelpPanel.prefab";
        public const string TooltipPath = "Assets/Game/Programming/Help/Prefabs/BlockTooltip.prefab";

        [MenuItem("Sprint2/Prepare Block Help")]
        public static void Apply()
        {
            CreatePanel();
            CreateTooltip();
            var shell = PrefabUtility.LoadPrefabContents(ProgrammingShellAssets.PrefabPath);
            try
            {
                ConfigureShell(shell);
                PrefabUtility.SaveAsPrefabAsset(shell, ProgrammingShellAssets.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(shell); }
            AssetDatabase.SaveAssets();
            Debug.Log("Saved block reference and tooltip are connected to ProgrammingShell.");
        }

        internal static void ConfigureShell(GameObject root)
        {
            var controller = root.GetComponent<BlockHelpController>();
            if (controller == null) controller = root.AddComponent<BlockHelpController>();
            var panel = root.GetComponentInChildren<BlockHelpPanel>(true);
            if (panel == null)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath);
                if (asset == null) asset = CreatePanel();
                panel = ((GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform)).GetComponent<BlockHelpPanel>();
            }
            var tooltip = root.GetComponentInChildren<BlockHelpTooltip>(true);
            if (tooltip == null)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(TooltipPath);
                if (asset == null) asset = CreateTooltip();
                tooltip = ((GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform)).GetComponent<BlockHelpTooltip>();
            }
            ProgrammingUiStyle.Fill(panel.Rect);
            panel.transform.SetAsLastSibling();
            tooltip.transform.SetAsLastSibling();
            panel.gameObject.SetActive(false);
            tooltip.gameObject.SetActive(false);

            var header = root.transform.Find("Header");
            var existing = header.Find("BlockHelp");
            var opener = existing != null ? existing.GetComponent<Button>() : MakeButton("BlockHelp", header, "Справочник", 12);
            var rect = (RectTransform)opener.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(250, -17);
            rect.sizeDelta = new Vector2(120, 28);
            controller.Panel = panel;
            controller.Tooltip = tooltip;
            controller.OpenButton = opener;
            controller.Editor = root.GetComponent<ProgrammingMenu>().Editor;
            controller.Tutorial = root.GetComponent<TutorialController>();
            controller.MatchControls = root.GetComponent<MatchControlsView>();
        }

        private static GameObject SaveView(GameObject root, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            root.SetActive(false);
            try { return PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { Object.DestroyImmediate(root); }
        }
    }
}

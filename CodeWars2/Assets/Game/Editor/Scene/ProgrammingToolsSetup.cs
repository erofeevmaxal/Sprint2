using Sprint2.Programming;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static class ProgrammingToolsSetup
    {
        [MenuItem("Sprint2/Update Programming Tools")]
        public static void UpdatePrefab()
        {
            const string path = "Assets/Game/Prefabs/ProgrammingEditor.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            Configure(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
        }

        public static void Configure(GameObject root)
        {
            var existing = root.GetComponent<ProgrammingToolsTab>();
            if (existing != null)
            {
                StretchCaption(existing.Caption);
                ConfigureMenuButton(existing);
                return;
            }

            var editor = root.GetComponent<NativeProgrammingEditor>();
            var tab = root.AddComponent<ProgrammingToolsTab>();
            var panel = MenuAssets.Box("ToolsPanel", root.transform, Vector2.zero,
                Vector2.zero, new Color(0.10f, 0.14f, 0.20f));
            panel.anchorMin = new Vector2(0, 1);
            panel.anchorMax = Vector2.one;
            panel.pivot = new Vector2(0.5f, 1);
            panel.sizeDelta = new Vector2(0, 248);
            panel.anchoredPosition = new Vector2(0, -36);
            tab.Panel = panel.gameObject;

            for (int i = 0; i < editor.UnitButtons.Length; i++)
                Place(editor.UnitButtons[i].transform, panel, i / 3f, (i + 1) / 3f, 0, 36);
            Place(editor.NewButton.transform, panel, 0, 0.5f, 42, 36);
            Place(editor.ExampleButton.transform, panel, 0.5f, 1, 42, 36);
            Place(editor.SaveName.transform, panel, 0, 0.62f, 84, 36);
            Place(editor.SaveButton.transform, panel, 0.62f, 1, 84, 36);
            Place(editor.Files.transform, panel, 0, 0.62f, 126, 36);
            Place(editor.LoadButton.transform, panel, 0.62f, 1, 126, 36);
            Place(editor.Feedback.transform, panel, 0, 1, 168, 72);

            tab.Toggle = MenuAssets.Button("ToolsTab", root.transform, "Инструменты ▼",
                Vector2.zero, new Color(0.17f, 0.23f, 0.34f), Vector2.zero);
            Place(tab.Toggle.transform, (RectTransform)root.transform, 0, 1, 0, 32);
            tab.Caption = tab.Toggle.GetComponentInChildren<Text>();
            tab.Caption.fontSize = 16;
            StretchCaption(tab.Caption);
            tab.WorkspaceArea = (RectTransform)root.transform.Find("WorkspaceArea");
            tab.WorkspaceArea.anchorMin = Vector2.zero;
            tab.WorkspaceArea.anchorMax = Vector2.one;
            tab.WorkspaceArea.offsetMin = Vector2.zero;
            tab.WorkspaceArea.offsetMax = new Vector2(0, -36);
            panel.gameObject.SetActive(false);
            ConfigureMenuButton(tab);

            var scroll = editor.Workspace.CodingArea.GetComponentInParent<ScrollRect>();
            scroll.scrollSensitivity = 0;
            scroll.gameObject.AddComponent<ProgrammingWorkspaceZoom>();
        }

        private static void ConfigureMenuButton(ProgrammingToolsTab tab)
        {
            var panel = (RectTransform)tab.Panel.transform;
            panel.sizeDelta = new Vector2(0, 290);
            if (tab.MenuButton == null)
                tab.MenuButton = MenuAssets.Button("Exit", panel, "В меню", Vector2.zero,
                    new Color(0.17f, 0.23f, 0.34f), Vector2.zero);
            Place(tab.MenuButton.transform, panel, 0, 1, 248, 36);
            var caption = tab.MenuButton.GetComponentInChildren<Text>();
            caption.fontSize = 16;
            StretchCaption(caption);
        }

        private static void StretchCaption(Text caption)
        {
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.one;
            caption.rectTransform.offsetMin = caption.rectTransform.offsetMax = Vector2.zero;
        }

        private static void Place(Transform item, RectTransform parent, float left, float right, float top, float height)
        {
            item.SetParent(parent, false);
            var rect = (RectTransform)item;
            rect.anchorMin = new Vector2(left, 1);
            rect.anchorMax = new Vector2(right, 1);
            rect.offsetMin = new Vector2(4, -top - height);
            rect.offsetMax = new Vector2(-4, -top);
        }
    }
}

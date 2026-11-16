using Sprint2.Programming;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    public static class ProgrammingToolsSetup
    {
        [MenuItem("Sprint2/Update Programming Tools")]
        public static void UpdatePrefab() => ProgrammingWorkspaceSetup.Create();

        public static void Configure(GameObject root)
        {
            ProgrammingWorkspaceAppearance.Configure(root);
            var editor = root.GetComponent<NativeProgrammingEditor>();
            var tab = root.GetComponent<ProgrammingToolsTab>();
            if (tab == null) tab = root.AddComponent<ProgrammingToolsTab>();
            foreach (var button in editor.UnitButtons) button.transform.SetParent(root.transform, false);
            foreach (var item in new Transform[] { editor.NewButton.transform, editor.ExampleButton.transform,
                editor.SaveName.transform, editor.SaveButton.transform, editor.Files.transform,
                editor.LoadButton.transform, editor.Feedback.transform }) item.SetParent(root.transform, false);
            foreach (string name in new[] { "ToolsPanel", "ToolsTab", "CodeToolbar", "FileDismiss", "ZoomControls" })
            {
                var old = root.transform.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }

            var area = (RectTransform)root.transform.Find("WorkspaceArea");
            Fill(area, 48);
            var toolbar = Box("CodeToolbar", root.transform, Panel);
            Top(toolbar.rectTransform, 0, 1, 0, 48);
            toolbar.rectTransform.offsetMin = new Vector2(0, -48);
            toolbar.rectTransform.offsetMax = Vector2.zero;
            var toolbox = root.GetComponent<ProgrammingToolboxPanel>();
            if (toolbox == null) toolbox = root.AddComponent<ProgrammingToolboxPanel>();
            if (toolbox.Toggle != null) Object.DestroyImmediate(toolbox.Toggle.gameObject);
            toolbox.Toggle = Button("BlocksToggle", toolbar.transform, "Блоки ›", 12);
            AllowReadOnlyInput(toolbox.Toggle.gameObject);
            var toggleRect = (RectTransform)toolbox.Toggle.transform;
            toggleRect.anchorMin = toggleRect.anchorMax = new Vector2(0, 0.5f);
            toggleRect.sizeDelta = new Vector2(78, 34);
            toggleRect.anchoredPosition = new Vector2(45, 0);
            toolbox.Caption = toolbox.Toggle.GetComponentInChildren<Text>();
            toolbox.Toolbox = (ProgrammingToolbox)editor.Workspace.Toolbox;
            toolbox.Scroll = editor.Workspace.CodingArea.GetComponentInParent<ScrollRect>();

            var tabs = Rect("Programs", toolbar.transform);
            AllowReadOnlyInput(tabs.gameObject);
            Fill(tabs);
            tabs.offsetMin = new Vector2(90, 5);
            tabs.offsetMax = new Vector2(-62, -5);
            for (int i = 0; i < editor.UnitButtons.Length; i++)
            {
                var button = editor.UnitButtons[i];
                button.transform.SetParent(tabs, false);
                var buttonRect = (RectTransform)button.transform;
                Top(buttonRect, i / (float)editor.UnitButtons.Length,
                    (i + 1) / (float)editor.UnitButtons.Length, 0, 36);
                Style(button, 12);
            }
            editor.SelectedTabColor = ActiveTab;
            editor.IdleTabColor = Panel;

            tab.Toggle = Button("File", toolbar.transform, "Файл", 12);
            tab.Caption = tab.Toggle.GetComponentInChildren<Text>();
            var fileRect = (RectTransform)tab.Toggle.transform;
            fileRect.anchorMin = fileRect.anchorMax = new Vector2(1, 0.5f);
            fileRect.sizeDelta = new Vector2(52, 34);
            fileRect.anchoredPosition = new Vector2(-32, 0);
            var dismiss = Box("FileDismiss", root.transform, Color.clear);
            Fill(dismiss.rectTransform, 48);
            tab.Dismiss = dismiss.gameObject.AddComponent<Button>();
            var panel = Box("ToolsPanel", root.transform, Panel);
            panel.sprite = Rounded;
            panel.type = Image.Type.Sliced;
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = Vector2.one;
            panel.rectTransform.pivot = Vector2.one;
            panel.rectTransform.sizeDelta = new Vector2(350, 236);
            panel.rectTransform.anchoredPosition = new Vector2(-8, -48);
            tab.Panel = panel.gameObject;

            Place(editor.NewButton.transform, panel.transform, 0, 0.5f, 12, 34);
            Place(editor.ExampleButton.transform, panel.transform, 0.5f, 1, 12, 34);
            Place(editor.SaveName.transform, panel.transform, 0, 0.64f, 58, 34);
            Place(editor.SaveButton.transform, panel.transform, 0.64f, 1, 58, 34);
            Place(editor.Files.transform, panel.transform, 0, 0.64f, 104, 34);
            Place(editor.LoadButton.transform, panel.transform, 0.64f, 1, 104, 34);
            Place(editor.Feedback.transform, panel.transform, 0, 1, 152, 64);
            foreach (var button in new[] { editor.NewButton, editor.ExampleButton, editor.SaveButton, editor.LoadButton }) Style(button, 12);
            foreach (var image in editor.SaveName.GetComponentsInChildren<Image>(true)) image.color = Line;
            foreach (var text in editor.SaveName.GetComponentsInChildren<Text>(true)) { text.color = Ink; text.fontSize = 13; }
            foreach (var image in editor.Files.GetComponentsInChildren<Image>(true)) image.color = Line;
            foreach (var text in editor.Files.GetComponentsInChildren<Text>(true)) { text.color = Ink; text.fontSize = 13; }
            editor.Feedback.color = Muted;
            editor.Feedback.fontSize = 12;
            panel.gameObject.SetActive(false);
            dismiss.gameObject.SetActive(false);

            Zoom(root, editor);
            ProgrammingHeaderLayout.ApplyEditor(root);
        }

        private static void Zoom(GameObject root, NativeProgrammingEditor editor)
        {
            var scroll = editor.Workspace.CodingArea.GetComponentInParent<ScrollRect>();
            AllowReadOnlyInput(scroll.gameObject);
            scroll.GetComponent<CanvasRenderer>().cullTransparentMesh = false;
            editor.BlockInput = scroll.content.GetComponent<CanvasGroup>();
            if (editor.BlockInput == null) editor.BlockInput = scroll.content.gameObject.AddComponent<CanvasGroup>();
            scroll.scrollSensitivity = 0;
            var zoom = scroll.GetComponent<ProgrammingWorkspaceZoom>();
            if (zoom == null) zoom = scroll.gameObject.AddComponent<ProgrammingWorkspaceZoom>();
            if (scroll.GetComponent<ProgrammingCanvasPan>() == null)
                scroll.gameObject.AddComponent<ProgrammingCanvasPan>();
            zoom.Workspace = editor.Workspace;
            var panel = Box("ZoomControls", root.transform, Panel);
            AllowReadOnlyInput(panel.gameObject);
            panel.sprite = Rounded;
            panel.type = Image.Type.Sliced;
            var rect = panel.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1, 0);
            rect.pivot = new Vector2(1, 0);
            rect.sizeDelta = new Vector2(220, 34);
            rect.anchoredPosition = new Vector2(-14, 14);
            zoom.ZoomOutButton = ZoomButton(panel.transform, "Minus", "−", -91, 30);
            zoom.ResetButton = ZoomButton(panel.transform, "Reset", "100%", -45, 60);
            zoom.ZoomInButton = ZoomButton(panel.transform, "Plus", "+", 1, 30);
            zoom.FrameButton = ZoomButton(panel.transform, "Frame", "Вписать", 60, 80);
            zoom.ScaleLabel = zoom.ResetButton.GetComponentInChildren<Text>();
            panel.transform.SetSiblingIndex(root.transform.Find("FileDismiss").GetSiblingIndex());
        }

        private static void AllowReadOnlyInput(GameObject target)
        {
            var group = target.GetComponent<CanvasGroup>();
            if (group == null) group = target.AddComponent<CanvasGroup>();
            group.ignoreParentGroups = true;
        }

        private static Button ZoomButton(Transform parent, string name, string caption, float x, float width)
        {
            var button = Button(name, parent, caption, 12);
            var rect = (RectTransform)button.transform;
            rect.sizeDelta = new Vector2(width, 30);
            rect.anchoredPosition = new Vector2(x, 0);
            return button;
        }

        private static void Place(Transform item, Transform parent, float left, float right, float top, float height)
        {
            item.SetParent(parent, false);
            Top((RectTransform)item, left, right, top, height);
            var rect = (RectTransform)item;
            rect.offsetMin += new Vector2(8, 0);
            rect.offsetMax -= new Vector2(8, 0);
        }
    }
}

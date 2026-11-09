using Sprint2.Presentation.Simulation;
using Sprint2.Programming;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    internal static class MatchControlsAssets
    {
        internal static void Apply(GameObject root)
        {
            var menu = root.GetComponent<ProgrammingMenu>();
            var view = root.GetComponent<MatchControlsView>();
            if (view == null) view = root.AddComponent<MatchControlsView>();
            view.Editor = menu.Editor;
            view.EditorInput = menu.Editor.GetComponent<CanvasGroup>();
            if (view.EditorInput == null) view.EditorInput = menu.Editor.gameObject.AddComponent<CanvasGroup>();

            var old = root.transform.Find("MatchControls");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var bar = Box("MatchControls", root.transform, Panel);
            bar.rectTransform.anchorMin = new Vector2(0, 0);
            bar.rectTransform.anchorMax = new Vector2(1, 0);
            bar.rectTransform.pivot = new Vector2(0.5f, 0);
            bar.rectTransform.sizeDelta = new Vector2(0, 48);
            bar.rectTransform.anchoredPosition = Vector2.zero;

            view.ReadyButton = Button("Ready", bar.transform, "Готов", 17);
            var buttonRect = (RectTransform)view.ReadyButton.transform;
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(1, 0.5f);
            buttonRect.sizeDelta = new Vector2(148, 36);
            buttonRect.anchoredPosition = new Vector2(-86, 0);
            view.ReadyButton.image.color = Accent;
            view.ReadyButton.GetComponentInChildren<Text>().color = AccentInk;

            view.Status = MenuAssets.Label("Status", bar.transform, "Подготовь программы своих роботов", 15,
                Vector2.zero, Vector2.zero, Muted);
            Fill(view.Status.rectTransform);
            view.Status.rectTransform.offsetMin = new Vector2(16, 0);
            view.Status.rectTransform.offsetMax = new Vector2(-176, 0);
            view.Status.alignment = TextAnchor.MiddleLeft;

            var previousWarning = root.transform.Find("ProgramWarning");
            if (previousWarning != null) Object.DestroyImmediate(previousWarning.gameObject);
            var warning = Box("ProgramWarning", root.transform, Hex("513b1d"));
            warning.raycastTarget = false;
            warning.rectTransform.anchorMin = new Vector2(0, 0);
            warning.rectTransform.anchorMax = new Vector2(0.33f, 0);
            warning.rectTransform.pivot = Vector2.zero;
            warning.rectTransform.sizeDelta = new Vector2(-24, 64);
            warning.rectTransform.anchoredPosition = new Vector2(12, 48);
            view.WarningPanel = warning.gameObject;
            view.WarningText = MenuAssets.Label("Message", warning.transform, "", 16,
                Vector2.zero, Vector2.zero, Hex("ffe6ae"));
            Fill(view.WarningText.rectTransform);
            view.WarningText.rectTransform.offsetMin = new Vector2(16, 6);
            view.WarningText.rectTransform.offsetMax = new Vector2(-16, -6);
            view.WarningText.alignment = TextAnchor.MiddleLeft;
            view.WarningText.resizeTextForBestFit = true;
            view.WarningText.resizeTextMinSize = 12;
            view.WarningText.resizeTextMaxSize = 16;
            view.WarningText.supportRichText = false;
            warning.gameObject.SetActive(false);

            var content = (RectTransform)root.transform.Find("Content");
            content.offsetMin = new Vector2(0, 48);
        }

        internal static void LimitRobotTabs(GameObject root)
        {
            var editor = root.GetComponent<NativeProgrammingEditor>();
            for (int i = 2; i < editor.UnitButtons.Length; i++)
                Object.DestroyImmediate(editor.UnitButtons[i].gameObject);
            System.Array.Resize(ref editor.UnitButtons, 2);
            for (int i = 0; i < 2; i++)
            {
                var rect = (RectTransform)editor.UnitButtons[i].transform;
                Top(rect, i * 0.5f, (i + 1) * 0.5f, 0, 36);
                editor.UnitButtons[i].GetComponentInChildren<Text>().text = $"Робот {i + 1}";
            }
        }
    }
}

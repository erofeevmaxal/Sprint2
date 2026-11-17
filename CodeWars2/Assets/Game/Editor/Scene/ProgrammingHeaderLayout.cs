using Sprint2.Programming;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static class ProgrammingHeaderLayout
    {
        public static void ApplyShell(GameObject root)
        {
            var header = (RectTransform)root.transform.Find("Header");
            header.offsetMin = new Vector2(0, -56);
            header.offsetMax = Vector2.zero;
            var content = (RectTransform)root.transform.Find("Content");
            content.offsetMin = Vector2.zero;
            content.offsetMax = new Vector2(0, -56);

            var controls = (RectTransform)header.Find("MatchControls");
            controls.anchorMin = Vector2.zero;
            controls.anchorMax = Vector2.one;
            controls.offsetMin = controls.offsetMax = Vector2.zero;
            controls.SetAsFirstSibling();

            var timer = controls.Find("RoundTimer");
            if (timer != null) Place((RectTransform)timer, new Vector2(0, 1), new Vector2(48, -17), new Vector2(64, 22));
            var status = controls.Find("Status").GetComponent<Text>();
            var statusRect = status.rectTransform;
            statusRect.anchorMin = new Vector2(0, 0);
            statusRect.anchorMax = new Vector2(1, 0);
            statusRect.pivot = new Vector2(0.5f, 0);
            statusRect.offsetMin = new Vector2(16, 5);
            statusRect.offsetMax = new Vector2(-480, 23);
            status.fontSize = 12;
            status.resizeTextForBestFit = true;
            status.resizeTextMinSize = 10;
            status.resizeTextMaxSize = 12;
            status.alignment = TextAnchor.MiddleLeft;
            Place((RectTransform)controls.Find("Ready"), new Vector2(1, 0.5f), new Vector2(-416, 0), new Vector2(104, 32));

            var modes = (RectTransform)header.Find("ViewModes");
            Place(modes, new Vector2(1, 0.5f), new Vector2(-184, 0), new Vector2(336, 32));
            Place((RectTransform)modes.Find("Code"), new Vector2(0, 0.5f), new Vector2(28, 0), new Vector2(56, 32));
            Place((RectTransform)modes.Find("Split"), new Vector2(0, 0.5f), new Vector2(134, 0), new Vector2(144, 32));
            Place((RectTransform)modes.Find("Simulation"), new Vector2(0, 0.5f), new Vector2(277, 0), new Vector2(130, 32));
            foreach (var text in modes.GetComponentsInChildren<Text>()) text.fontSize = 12;
            controls.Find("Ready").GetComponentInChildren<Text>().fontSize = 14;
        }

        public static void ApplyEditor(GameObject root)
        {
            var toolbar = (RectTransform)root.transform.Find("CodeToolbar");
            toolbar.offsetMin = new Vector2(0, -40);
            toolbar.offsetMax = Vector2.zero;
            ((RectTransform)root.transform.Find("WorkspaceArea")).offsetMax = new Vector2(0, -40);
            Place((RectTransform)toolbar.Find("File"), new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(56, 30));
            var toolbox = root.GetComponent<ProgrammingToolboxPanel>();
            var toggle = (RectTransform)toolbox.Toggle.transform;
            toggle.SetParent(toolbox.Toolbox.transform.parent, false);
            float width = ((RectTransform)toolbox.Toolbox.transform).rect.width;
            Place(toggle, new Vector2(0, 1), new Vector2(width + 14, -24), new Vector2(28, 40));
            toggle.SetAsLastSibling();
            toolbox.Caption.text = "◀";
            toolbox.Caption.fontSize = 18;
            var tabs = (RectTransform)toolbar.Find("Programs");
            tabs.anchorMin = new Vector2(0, 0);
            tabs.anchorMax = new Vector2(1, 1);
            tabs.offsetMin = new Vector2(72, 5);
            tabs.offsetMax = new Vector2(-8, -5);
            var buttons = root.GetComponent<NativeProgrammingEditor>().UnitButtons;
            for (int i = 0; i < buttons.Length; i++)
            {
                var rect = (RectTransform)buttons[i].transform;
                rect.anchorMin = new Vector2(i / (float)buttons.Length, 0);
                rect.anchorMax = new Vector2((i + 1) / (float)buttons.Length, 1);
                rect.offsetMin = new Vector2(3, 0);
                rect.offsetMax = new Vector2(-3, 0);
            }

            var panel = (RectTransform)root.transform.Find("ToolsPanel");
            panel.anchorMin = panel.anchorMax = new Vector2(0, 1);
            panel.pivot = new Vector2(0, 1);
            panel.anchoredPosition = new Vector2(8, -40);
            ((RectTransform)root.transform.Find("FileDismiss")).offsetMax = new Vector2(0, -40);
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }
    }
}

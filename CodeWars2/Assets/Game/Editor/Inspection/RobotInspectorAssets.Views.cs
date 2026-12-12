using Sprint2.Presentation.Simulation.Inspection;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static partial class RobotInspectorAssets
    {
        private static GameObject CreatePanel()
        {
            var face = ProgrammingUiStyle.Box("RobotInspectorPanel", null, ProgrammingUiStyle.Background);
            face.raycastTarget = true;
            var panel = face.gameObject.AddComponent<RobotInspectorPanel>();
            panel.ApplyLayout(320, 400);

            var header = ProgrammingUiStyle.Box("Header", face.transform, ProgrammingUiStyle.Panel);
            Top(header.rectTransform, 0, 0, 0, 44);
            header.raycastTarget = false;
            var heading = Label("Heading", header.transform, "Что делает робот?", 15, ProgrammingUiStyle.Ink);
            heading.fontStyle = FontStyle.Bold;
            heading.alignment = TextAnchor.MiddleLeft;
            Top(heading.rectTransform, 12, 48, 4, 36);
            panel.Close = Button("Close", header.transform, "×", 22);
            var close = (RectTransform)panel.Close.transform;
            close.anchorMin = close.anchorMax = Vector2.one;
            close.pivot = Vector2.one;
            close.anchoredPosition = new Vector2(-6, -6);
            close.sizeDelta = new Vector2(32, 32);

            panel.DetailsScroll = MakeDetails(face.transform);
            var content = panel.DetailsScroll.content;
            panel.Title = Label("Robot", content, "Робот", 17, ProgrammingUiStyle.Accent);
            panel.Title.fontStyle = FontStyle.Bold;
            panel.Program = Detail("Program", "Программа", content);
            panel.Command = Detail("Command", "Команда", content);
            panel.Status = Detail("Status", "Сейчас", content);
            panel.LastResult = Detail("LastResult", "Последний записанный результат", content);
            panel.Variables = Detail("Variables", "Переменные", content);
            panel.Notice = Label("Notice", content, "", 13, ProgrammingUiStyle.Accent);

            panel.Help = Button("Help", face.transform, "О команде", 13);
            var help = (RectTransform)panel.Help.transform;
            help.anchorMin = Vector2.zero;
            help.anchorMax = Vector2.right;
            help.offsetMin = new Vector2(10, 10);
            help.offsetMax = new Vector2(-10, 44);
            panel.Help.interactable = false;
            return SavePanel(face.gameObject);
        }

        private static Text Detail(string name, string caption, Transform parent)
        {
            var label = Label(name + "Caption", parent, caption, 11, ProgrammingUiStyle.Muted);
            label.gameObject.AddComponent<LayoutElement>().minHeight = 16;
            return Label(name, parent, "—", 13, ProgrammingUiStyle.Ink);
        }

        private static Text Label(string name, Transform parent, string text, int size, Color color)
        {
            var label = StartMenuAssets.Label(name, parent, text, size, Vector2.zero, Vector2.zero, color);
            label.alignment = TextAnchor.UpperLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.supportRichText = false;
            label.raycastTarget = false;
            return label;
        }

        private static Button Button(string name, Transform parent, string caption, int size)
        {
            var button = ProgrammingUiStyle.Button(name, parent, caption, size);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var label = button.GetComponentInChildren<Text>();
            label.supportRichText = false;
            label.raycastTarget = false;
            return button;
        }

        private static void Top(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}

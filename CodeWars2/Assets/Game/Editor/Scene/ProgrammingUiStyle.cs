using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    internal static class ProgrammingUiStyle
    {
        internal static readonly Color Background = Hex("101512");
        internal static readonly Color Panel = Hex("18201b");
        internal static readonly Color Work = Hex("141b16");
        internal static readonly Color Ink = Hex("e8eee5");
        internal static readonly Color Muted = Hex("a0afa3");
        internal static readonly Color Line = Hex("344238");
        internal static readonly Color Accent = Hex("c5f36b");
        internal static readonly Color AccentInk = Hex("192610");
        internal static readonly Color ActiveTab = Hex("303e27");

        internal static Sprite Rounded => AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/Art/UI/Presentation/Menu/Textures/Rounded.png");

        internal static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        internal static void Fill(RectTransform rect, float top = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = new Vector2(0, -top);
        }

        internal static void Top(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(left, 1);
            rect.anchorMax = new Vector2(right, 1);
            rect.pivot = new Vector2(0.5f, 1);
            rect.offsetMin = new Vector2(4, -top - height);
            rect.offsetMax = new Vector2(-4, -top);
        }

        internal static Image Box(string name, Transform parent, Color color)
        {
            var image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        internal static Button Button(string name, Transform parent, string caption, int fontSize = 13)
        {
            var button = MenuAssets.Button(name, parent, caption, Vector2.zero, Panel, Vector2.zero);
            Style(button, fontSize);
            return button;
        }

        internal static void Style(Button button, int fontSize = 13)
        {
            button.image.sprite = Rounded;
            button.image.type = Image.Type.Sliced;
            button.image.color = Panel;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.86f, 0.94f, 0.86f);
            colors.pressedColor = new Color(0.72f, 0.82f, 0.72f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            var label = button.GetComponentInChildren<Text>();
            label.fontSize = fontSize;
            label.color = Ink;
            Fill(label.rectTransform);
        }

        internal static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var color);
            return color;
        }
    }
}

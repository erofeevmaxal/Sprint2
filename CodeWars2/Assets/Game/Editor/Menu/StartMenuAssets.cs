using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    internal static class StartMenuAssets
    {
        internal static readonly Color Background = Hex("101512");
        internal static readonly Color Panel = Hex("18201b");
        internal static readonly Color Ink = Hex("edf3e9");
        internal static readonly Color Muted = Hex("a2afa4");
        internal static readonly Color Line = Hex("344238");
        internal static readonly Color Accent = Hex("c5f36b");
        internal static readonly Color AccentInk = Hex("192610");
        internal static readonly Color Selected = Hex("5bb9a2");

        internal static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        internal static void Stretch(RectTransform rect, float inset = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
        }

        internal static Image Image(string name, Transform parent, Vector2 size, Vector2 position,
            Color color, Sprite sprite = null)
        {
            var image = Rect(name, parent, size, position).gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.type = sprite == null ? UnityEngine.UI.Image.Type.Simple : UnityEngine.UI.Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        internal static Text Label(string name, Transform parent, string text, int size,
            Vector2 bounds, Vector2 position, Color color)
        {
            var label = Rect(name, parent, bounds, position).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.text = text;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        internal static Button Button(string name, Transform parent, string text,
            Vector2 size, Vector2 position, Color fill, Color textColor, bool border = true)
        {
            var outer = Image(name, parent, size, position, Line, StartMenuSprites.Rounded);
            outer.raycastTarget = true;
            var face = Image("Face", outer.transform, size, Vector2.zero, fill, StartMenuSprites.Rounded);
            Stretch(face.rectTransform, border ? 1 : 0);
            var button = outer.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.94f, 0.94f, 0.94f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1, 1, 1, 0.45f);
            button.colors = colors;
            var label = Label("Label", outer.transform, text, 15, size, Vector2.zero, textColor);
            Stretch(label.rectTransform, 6);
            return button;
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var color);
            return color;
        }
    }
}

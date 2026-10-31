using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    internal static class MenuAssets
    {
        internal static RectTransform Box(string name, Transform parent, Vector2 size, Vector2 position, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            obj.GetComponent<Image>().color = color;
            return rect;
        }

        internal static Text Label(string name, Transform parent, string value, int size,
            Vector2 bounds, Vector2 position, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var label = obj.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.rectTransform.sizeDelta = bounds;
            label.rectTransform.anchoredPosition = position;
            return label;
        }

        internal static Button Button(string name, Transform parent, string caption, Vector2 position,
            Color color, Vector2 size)
        {
            var rect = Box(name, parent, size, position, color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            Label("Text", rect, caption, 20, size, Vector2.zero, Color.white);
            return button;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming.Help
{
    public sealed class BlockHelpTooltip : MonoBehaviour
    {
        public Text Title;
        public Text Summary;
        public Text ValueType;
        public Text Hint;
        public RectTransform Rect => (RectTransform)transform;
        private readonly Vector3[] corners = new Vector3[4];

        public void Show(BlockHelpEntry entry)
        {
            Title.text = entry.Title;
            Summary.text = entry.Summary;
            ValueType.text = string.IsNullOrWhiteSpace(entry.ValueType) ? string.Empty : "Значение: " + entry.ValueType;
            ValueType.gameObject.SetActive(!string.IsNullOrWhiteSpace(entry.ValueType));
            Hint.text = "F1 — подробнее";
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        public void Place(Vector2 screenPosition, RectTransform boundary = null)
        {
            var parent = (RectTransform)transform.parent;
            var canvas = GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPosition, camera, out var point);
            var available = AvailableBounds(parent, boundary);
            float width = Mathf.Min(340, Mathf.Max(1, available.width - 16));
            Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            float y = 12;
            y = PlaceText(Title, y, 22);
            y = PlaceText(Summary, y + 6, 20);
            if (ValueType.gameObject.activeSelf) y = PlaceText(ValueType, y + 8, 18);
            y = PlaceText(Hint, y + 10, 18) + 12;
            Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, y);
            float scale = Mathf.Min(1, Mathf.Max(1, available.height - 16) / y);
            Rect.localScale = Vector3.one * scale;
            Rect.anchorMin = Rect.anchorMax = parent.pivot;
            Rect.pivot = new Vector2(0, 1);
            float x = point.x + 16;
            float top = point.y - 20;
            if (x + width * scale > available.xMax - 8) x = point.x - width * scale - 16;
            if (top - y * scale < available.yMin + 8) top = point.y + y * scale + 20;
            x = Mathf.Clamp(x, available.xMin + 8, available.xMax - width * scale - 8);
            top = Mathf.Clamp(top, available.yMin + y * scale + 8, available.yMax - 8);
            Rect.anchoredPosition = new Vector2(x, top);
        }

        private UnityEngine.Rect AvailableBounds(RectTransform parent, RectTransform boundary)
        {
            if (boundary == null) return parent.rect;
            boundary.GetWorldCorners(corners);
            Vector2 minimum = parent.InverseTransformPoint(corners[0]);
            Vector2 maximum = minimum;
            foreach (var corner in corners)
            {
                Vector2 point = parent.InverseTransformPoint(corner);
                minimum = Vector2.Min(minimum, point);
                maximum = Vector2.Max(maximum, point);
            }
            minimum = Vector2.Max(minimum, parent.rect.min);
            maximum = Vector2.Min(maximum, parent.rect.max);
            return new UnityEngine.Rect(minimum, maximum - minimum);
        }

        private static float PlaceText(Text label, float top, float minimum)
        {
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(14, -top - minimum);
            rect.offsetMax = new Vector2(-14, -top);
            float height = Mathf.Max(label.preferredHeight, minimum);
            rect.offsetMin = new Vector2(14, -top - height);
            return top + height;
        }
    }
}

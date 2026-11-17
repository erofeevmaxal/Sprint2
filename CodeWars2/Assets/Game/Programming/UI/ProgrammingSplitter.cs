using UnityEngine;
using UnityEngine.EventSystems;

namespace Sprint2.Programming
{
    public sealed class ProgrammingSplitter : MonoBehaviour, IPointerDownHandler,
        IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler
    {
        public RectTransform EditorPanel;
        public float Position = 0.6f;

        private float appliedWidth = -1;

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;
        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);
        public void OnBeginDrag(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            var parent = (RectTransform)transform.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position,
                eventData.pressEventCamera, out var point);
            float fraction = (point.x - parent.rect.xMin) / parent.rect.width;
            float minimum = Mathf.Min(0.45f, 360 / parent.rect.width);
            float maximum = 1 - Mathf.Min(0.35f, 280 / parent.rect.width);
            Position = Mathf.Clamp(fraction, minimum, maximum);
        }

        public void Apply()
        {
            float width = Position;

            if (Mathf.Approximately(width, appliedWidth)) return;
            appliedWidth = width;

            EditorPanel.anchorMax = new Vector2(width, 1);
            EditorPanel.offsetMin = EditorPanel.offsetMax = Vector2.zero;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(width, 0);
            rect.anchorMax = new Vector2(width, 1);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(12, 0);
            rect.anchoredPosition = Vector2.zero;
            var line = (RectTransform)transform.Find("Line");
            line.anchorMin = new Vector2(0.5f, 0);
            line.anchorMax = new Vector2(0.5f, 1);
            line.pivot = new Vector2(0.5f, 0.5f);
            rect.SetAsLastSibling();
        }
    }
}

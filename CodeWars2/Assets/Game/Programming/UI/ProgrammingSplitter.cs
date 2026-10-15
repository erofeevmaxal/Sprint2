using UnityEngine;
using UnityEngine.EventSystems;

namespace Sprint2.Programming
{
    public sealed class ProgrammingSplitter : MonoBehaviour, IPointerDownHandler,
        IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler
    {
        public RectTransform EditorPanel;
        public RectTransform Sidebar;
        public float Position = 0.5f;

        private float appliedWidth = -1;

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;
        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);
        public void OnBeginDrag(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            var parent = (RectTransform)transform.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position,
                eventData.pressEventCamera, out var point);
            float fraction = Mathf.Clamp01((point.x - parent.rect.xMin) / parent.rect.width);
            Position = fraction < 0.025f ? 0 : fraction > 0.975f ? 1 :
                Mathf.Abs(fraction - 0.5f) < 0.025f ? 0.5f : fraction;
        }

        public void Apply(bool programming)
        {
            float width = programming ? Position : 0;
            Sidebar.gameObject.SetActive(true);
            gameObject.SetActive(programming);

            if (Mathf.Approximately(width, appliedWidth)) return;
            appliedWidth = width;

            EditorPanel.anchorMax = new Vector2(width, 1);
            EditorPanel.offsetMin = EditorPanel.offsetMax = Vector2.zero;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(width, 0);
            rect.anchorMax = new Vector2(width, 1);
            rect.pivot = new Vector2(width, 0.5f);
            rect.sizeDelta = new Vector2(24, 0);
            rect.anchoredPosition = Vector2.zero;
            var line = (RectTransform)transform.Find("Line");
            line.anchorMin = new Vector2(width, 0);
            line.anchorMax = new Vector2(width, 1);
            line.pivot = new Vector2(width, 0.5f);
            rect.SetAsLastSibling();
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    [RequireComponent(typeof(ScrollRect))]
    public sealed class ProgrammingWorkspaceZoom : MonoBehaviour, IScrollHandler, IBeginDragHandler
    {
        private ScrollRect scroll;
        private float targetScale;
        private Vector2 zoomPosition;
        private Camera eventCamera;

        private void Awake()
        {
            scroll = GetComponent<ScrollRect>();
            scroll.scrollSensitivity = 0;
            targetScale = scroll.content.localScale.x;
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (eventData.scrollDelta.y == 0 || eventData.dragging) return;

            zoomPosition = eventData.position;
            eventCamera = eventData.enterEventCamera;
            targetScale = Mathf.Clamp(targetScale * Mathf.Exp(eventData.scrollDelta.y * 0.08f), 0.4f, 2.5f);
            scroll.StopMovement();
        }

        private void Update()
        {
            var content = scroll.content;
            float currentScale = content.localScale.x;
            if (currentScale == targetScale) return;

            float scale = Mathf.Lerp(currentScale, targetScale, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
            if (Mathf.Abs(scale - targetScale) < 0.0001f) scale = targetScale;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(content, zoomPosition,
                eventCamera, out var point);
            var before = content.TransformPoint(point);

            scroll.StopMovement();
            content.localScale = Vector3.one * scale;
            content.position += before - content.TransformPoint(point);
        }

        public void OnBeginDrag(PointerEventData eventData) => targetScale = scroll.content.localScale.x;

        private void OnDisable()
        {
            if (scroll != null) targetScale = scroll.content.localScale.x;
        }
    }
}

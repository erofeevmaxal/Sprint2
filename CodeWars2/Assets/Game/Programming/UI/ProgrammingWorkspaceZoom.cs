using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UBlockly.UGUI;

namespace Sprint2.Programming
{
    [RequireComponent(typeof(ScrollRect))]
    public sealed class ProgrammingWorkspaceZoom : MonoBehaviour, IScrollHandler, IBeginDragHandler
    {
        public Button ZoomInButton;
        public Button ZoomOutButton;
        public Button ResetButton;
        public Button FrameButton;
        public Text ScaleLabel;
        public WorkspaceView Workspace;

        private ScrollRect scroll;
        private float targetScale;
        private Vector2 zoomPosition;
        private Camera eventCamera;

        private void Awake()
        {
            scroll = GetComponent<ScrollRect>();
            scroll.scrollSensitivity = 0;
            targetScale = scroll.content.localScale.x;
            ZoomInButton.onClick.AddListener(() => ZoomBy(1.2f));
            ZoomOutButton.onClick.AddListener(() => ZoomBy(1 / 1.2f));
            ResetButton.onClick.AddListener(() => ZoomTo(1));
            FrameButton.onClick.AddListener(FrameAll);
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
            ScaleLabel.text = Mathf.RoundToInt(currentScale * 100) + "%";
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

        public void OnBeginDrag(PointerEventData eventData) => CancelZoom();

        public void CancelZoom() => targetScale = scroll.content.localScale.x;

        private void ZoomBy(float factor) => ZoomTo(targetScale * factor);

        private void ZoomTo(float scale)
        {
            eventCamera = GetComponentInParent<Canvas>().worldCamera;
            zoomPosition = RectTransformUtility.WorldToScreenPoint(eventCamera,
                scroll.viewport.TransformPoint(scroll.viewport.rect.center));
            targetScale = Mathf.Clamp(scale, 0.4f, 2.5f);
        }

        public void FrameAll()
        {
            var views = Workspace.CodingArea.GetComponentsInChildren<BlockView>();
            if (views.Length == 0) return;

            var bounds = new Bounds();
            bool first = true;
            var corners = new Vector3[4];
            foreach (var view in views)
            {
                view.ViewTransform.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var point = scroll.content.InverseTransformPoint(corner);
                    if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                    else bounds.Encapsulate(point);
                }
            }

            float scale = Mathf.Min((scroll.viewport.rect.width - 64) / Mathf.Max(1, bounds.size.x),
                (scroll.viewport.rect.height - 96) / Mathf.Max(1, bounds.size.y));
            targetScale = Mathf.Clamp(scale, 0.4f, 1);
            scroll.StopMovement();
            scroll.content.localScale = Vector3.one * targetScale;
            scroll.content.position += scroll.viewport.TransformPoint(scroll.viewport.rect.center)
                - scroll.content.TransformPoint(bounds.center);
        }

        private void OnDisable()
        {
            if (scroll != null) targetScale = scroll.content.localScale.x;
        }
    }
}

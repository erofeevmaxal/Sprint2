using UnityEngine;
using UnityEngine.EventSystems;

namespace Sprint2.Presentation.Simulation
{
    public sealed class ArenaViewportNavigation : MonoBehaviour, IInitializePotentialDragHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        [Min(0.1f)] public float MinimumSize = 3;
        [Min(0.1f)] public float MaximumSize = 30;
        [Min(0.01f)] public float ZoomSensitivity = 0.12f;

        private RectTransform viewport;
        private Camera arenaCamera;
        private Vector2 lastPoint;
        private bool panning;
        private float targetSize;
        private Vector2 zoomPosition;
        private Camera zoomEventCamera;

        private void Awake()
        {
            viewport = (RectTransform)transform;
            arenaCamera = Camera.main;
        }

        private void OnEnable() => targetSize = arenaCamera.orthographicSize;

        private void Update()
        {
            var area = viewport.rect;
            if (area.width > 0 && area.height > 0) arenaCamera.aspect = area.width / area.height;
            float currentSize = arenaCamera.orthographicSize;
            if (currentSize == targetSize)
                return;

            float size = Mathf.Lerp(currentSize, targetSize, 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime));
            if (Mathf.Abs(size - targetSize) < 0.0001f)
                size = targetSize;

            var before = WorldPoint(zoomPosition, zoomEventCamera);
            arenaCamera.orthographicSize = size;
            arenaCamera.transform.position += before - WorldPoint(zoomPosition, zoomEventCamera);
        }

        internal void FrameTrainingArea(Vector2 center, float halfWidth, float halfHeight)
        {
            var area = viewport.rect;
            if (area.width <= 0 || area.height <= 0) return;
            float aspect = area.width / area.height;
            targetSize = Mathf.Clamp(Mathf.Max(halfHeight, halfWidth / aspect), MinimumSize, MaximumSize);
            arenaCamera.orthographicSize = targetSize;
            arenaCamera.aspect = aspect;
            arenaCamera.transform.position = new Vector3(center.x, center.y, arenaCamera.transform.position.z);
            panning = false;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Middle)
                eventData.useDragThreshold = false;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Middle)
                return;

            panning = true;
            targetSize = arenaCamera.orthographicSize;
            lastPoint = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!panning || eventData.button != PointerEventData.InputButton.Middle)
                return;

            var before = WorldPoint(lastPoint, eventData.pressEventCamera);
            var after = WorldPoint(eventData.position, eventData.pressEventCamera);
            arenaCamera.transform.position += before - after;
            lastPoint = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Middle)
                panning = false;
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (eventData.scrollDelta.y == 0 || panning)
                return;

            zoomPosition = eventData.position;
            zoomEventCamera = eventData.enterEventCamera;
            targetSize = Mathf.Clamp(targetSize
                * Mathf.Exp(-eventData.scrollDelta.y * ZoomSensitivity), MinimumSize, MaximumSize);
        }

        private Vector3 WorldPoint(Vector2 screenPoint, Camera eventCamera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, screenPoint, eventCamera, out var point);
            var rect = viewport.rect;
            return arenaCamera.ViewportToWorldPoint(new Vector3(
                (point.x - rect.xMin) / rect.width,
                (point.y - rect.yMin) / rect.height,
                arenaCamera.nearClipPlane));
        }

        private void OnDisable() => panning = false;
    }
}

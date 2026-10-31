using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    [RequireComponent(typeof(ScrollRect))]
    public sealed class ProgrammingCanvasPan : MonoBehaviour
    {
        private readonly List<RaycastResult> hits = new List<RaycastResult>();
        private ScrollRect scroll;
        private ProgrammingWorkspaceZoom zoom;
        private Camera eventCamera;
        private Vector2 lastPoint;
        private bool panning;

        private void Awake()
        {
            scroll = GetComponent<ScrollRect>();
            zoom = GetComponent<ProgrammingWorkspaceZoom>();
            eventCamera = GetComponentInParent<Canvas>().worldCamera;
            scroll.horizontal = scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Unrestricted;
            scroll.inertia = false;
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.middleButton.wasPressedThisFrame) BeginPan(mouse.position.ReadValue());
            if (panning && mouse.middleButton.isPressed) DragPan(mouse.position.ReadValue());
            if (mouse.middleButton.wasReleasedThisFrame) EndPan();
        }

        public bool BeginPan(Vector2 screenPoint)
        {
            hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPoint }, hits);
            panning = RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport, screenPoint, eventCamera)
                && hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(scroll.transform);
            if (!panning) return false;

            scroll.StopMovement();
            zoom.CancelZoom();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(scroll.viewport, screenPoint, eventCamera, out lastPoint);
            return true;
        }

        public void DragPan(Vector2 screenPoint)
        {
            if (!panning) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(scroll.viewport, screenPoint, eventCamera, out var point);
            scroll.content.anchoredPosition += point - lastPoint;
            lastPoint = point;
        }

        public void EndPan() => panning = false;

        private void OnDisable() => EndPan();
    }
}

using System.Collections.Generic;
using UBlockly.UGUI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Sprint2.Programming.Help
{
    public sealed partial class BlockHelpController
    {
        private readonly List<RaycastResult> hoverHits = new();
        private PointerEventData hoverPointer;
        private EventSystem hoverEvents;
        private BlockView hoveredView;
        private Vector2 hoverOrigin;
        private float hoverSince;
        private string tooltipType;

        private BlockHelpEntry HoveredEntry()
        {
            var view = BlockUnderPointer();
            return view != null && view.Block != null && BlockHelpCatalog.TryGet(view.Block.Type, out var entry)
                ? entry : null;
        }

        private BlockView BlockUnderPointer()
        {
            var mouse = Mouse.current;
            var events = EventSystem.current;
            if (mouse == null || events == null || !Editor.IsInitialized || !Editor.gameObject.activeInHierarchy)
                return null;
            if (events != hoverEvents)
            {
                hoverEvents = events;
                hoverPointer = new PointerEventData(events);
            }
            hoverPointer.position = mouse.position.ReadValue();
            hoverHits.Clear();
            events.RaycastAll(hoverPointer, hoverHits);
            if (hoverHits.Count == 0) return null;
            var target = hoverHits[0].gameObject;
            if (!target.transform.IsChildOf(Editor.transform)) return null;
            return target.GetComponentInParent<BlockView>();
        }

        private void UpdateHover()
        {
            if (!PointerIsIdle() || EditingText() || Editor.ProgramMenuOpen)
            {
                ResetHover();
                return;
            }
            var view = BlockUnderPointer();
            if (view == null || view.Block == null || !BlockHelpCatalog.TryGet(view.Block.Type, out var entry))
            {
                ResetHover();
                return;
            }
            Vector2 point = Mouse.current.position.ReadValue();
            if (view != hoveredView || Vector2.Distance(point, hoverOrigin) > 5)
            {
                hoveredView = view;
                hoverOrigin = point;
                hoverSince = Time.unscaledTime;
                tooltipType = null;
                Tooltip.Hide();
            }
            if (Time.unscaledTime - hoverSince < 0.55f) return;
            if (tooltipType != entry.Type)
            {
                Tooltip.Show(entry);
                Tooltip.transform.SetAsLastSibling();
                tooltipType = entry.Type;
            }
            Tooltip.Place(point, (RectTransform)Editor.transform);
        }

        private void ResetHover()
        {
            hoveredView = null;
            tooltipType = null;
            Tooltip.Hide();
        }
    }
}

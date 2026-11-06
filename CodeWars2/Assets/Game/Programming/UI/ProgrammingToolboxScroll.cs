using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class ProgrammingToolboxScroll : ScrollRect
    {
        public override void OnBeginDrag(PointerEventData eventData)
        {
            // The wheel moves the list. A drag on a block is handled by its own view.
        }

        public override void OnScroll(PointerEventData eventData)
        {
            if (!horizontal || Keyboard.current?.shiftKey.isPressed != true)
            {
                base.OnScroll(eventData);
                return;
            }

            Vector2 delta = eventData.scrollDelta;
            eventData.scrollDelta = new Vector2(delta.x + delta.y, 0);
            base.OnScroll(eventData);
            eventData.scrollDelta = delta;
        }
    }
}

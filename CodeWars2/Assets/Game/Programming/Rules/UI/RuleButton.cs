using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sprint2.Programming.Rules
{
    public sealed class RuleButton : Button
    {
        public Text Caption;
        public RuleIcon Icon;
        internal Action Hover;
        internal Action Leave;
        internal Action Context;
        internal Action<Vector2> Press;
        internal bool Dragged;

        internal RectTransform Rect => (RectTransform)transform;

        public override void OnPointerEnter(PointerEventData data)
        {
            base.OnPointerEnter(data);
            Hover?.Invoke();
        }

        public override void OnPointerExit(PointerEventData data)
        {
            base.OnPointerExit(data);
            Leave?.Invoke();
        }

        public override void OnPointerDown(PointerEventData data)
        {
            Dragged = false;
            base.OnPointerDown(data);
            if (data.button == PointerEventData.InputButton.Left) Press?.Invoke(data.position);
        }

        public override void OnPointerClick(PointerEventData data)
        {
            if (Dragged) return;
            if (data.button == PointerEventData.InputButton.Right) Context?.Invoke();
            else base.OnPointerClick(data);
        }
    }
}

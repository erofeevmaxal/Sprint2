using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private bool cursorHint;
        private RectTransform HintBox => (RectTransform)Hint.transform.parent;

        private void HideHint()
        {
            cursorHint = false;
            HintBox.gameObject.SetActive(false);
        }

        private void Tooltip(RuleButton b, Func<string> value)
        {
            b.Hover = () =>
            {
                if (dragging || Busy || MenuOpen || HintBox.gameObject.activeSelf && !float.IsPositiveInfinity(hideHint)) return;
                cursorHint = b == Copy || b == Paste || b == Clear;
                HintBox.SetAsLastSibling();
                HintBox.GetComponent<Image>().color = Gold;
                Hint.color = Ink;
                Hint.fontStyle = FontStyle.Bold;
                Hint.text = value();
                HintBox.gameObject.SetActive(true);
                hideHint = float.PositiveInfinity;

                if (cursorHint && Mouse.current != null) PositionCursorHint(Mouse.current.position.ReadValue());
                else if (cursorHint) PlaceBelow(HintBox, b.Rect, HintBox.rect.width, HintBox.rect.height, 5);
                else PositionBy(HintBox, b.Rect);
            };
            b.Leave = () => { if (float.IsPositiveInfinity(hideHint)) HideHint(); };
        }

        private void PositionCursorHint(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screen, null, out var local);
            float x = local.x - Root.rect.xMin - HintBox.rect.width / 2;
            float y = Root.rect.yMax - local.y + 22;
            HintBox.anchoredPosition = new Vector2(
                Mathf.Clamp(x, 4, Mathf.Max(4, Root.rect.width - HintBox.rect.width - 4)),
                -Mathf.Min(y, Root.rect.height - HintBox.rect.height - 4));
        }
    }
}

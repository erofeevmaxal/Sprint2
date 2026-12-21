using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        public Image HintPointer;
        internal event Action HintShown;

        private static readonly Color HintColor = new Color32(214, 200, 159, 255);

        private void ShowFirstUse(string message)
        {
            Notify(message);
            HintBox.GetComponent<Image>().color = HintColor;
            Hint.color = Ink;
            float width = Mathf.Min(520, Root.rect.width - 32);
            Hint.resizeTextForBestFit = false;
            Hint.fontSize = 22;
            Hint.rectTransform.sizeDelta = new Vector2(width - 40, 0);
            float height = Mathf.Ceil(Hint.preferredHeight);
            Hint.rectTransform.sizeDelta = new Vector2(width - 40, height);
            HintBox.sizeDelta = new Vector2(width, height + 36);
            HintBox.anchoredPosition = new Vector2((Root.rect.width - width) / 2, -EditorTop);
            HintBox.SetAsLastSibling();
            hideHint = Time.unscaledTime + 10;
        }

        private void PointToEditor()
        {
            float right = Panel.anchoredPosition.x + Panel.rect.width;
            bool beside = right + 26 + HintBox.rect.width <= Root.rect.width;
            var pointer = HintPointer.rectTransform;
            pointer.anchorMin = pointer.anchorMax = new Vector2(0, 1);
            if (beside)
            {
                HintBox.anchoredPosition = new Vector2(right + 18, Panel.anchoredPosition.y);
                pointer.anchoredPosition = new Vector2(0, -42);
            }
            else
            {
                PlaceBelow(HintBox, Panel, HintBox.rect.width, HintBox.rect.height, 18);
                bool above = HintBox.anchoredPosition.y > Panel.anchoredPosition.y;
                float center = Panel.anchoredPosition.x + Panel.rect.width / 2 - HintBox.anchoredPosition.x;
                pointer.anchoredPosition = new Vector2(Mathf.Clamp(center, 24, HintBox.rect.width - 24),
                    above ? -HintBox.rect.height : 0);
            }
            HintPointer.color = HintColor;
            HintPointer.gameObject.SetActive(true);
        }

        private bool cursorHint;
        private RectTransform HintBox => (RectTransform)Hint.transform.parent;

        private void HideHint()
        {
            HintPointer.gameObject.SetActive(false);
            activeTip = null;
            cursorHint = false;
            Hint.resizeTextForBestFit = true;
            Hint.fontSize = 14;
            Hint.rectTransform.sizeDelta = new Vector2(236, 46);
            HintBox.sizeDelta = new Vector2(248, 46);
            HintBox.gameObject.SetActive(false);
        }

        private void Tooltip(RuleButton b, Func<string> value)
        {
            b.Hover = () =>
            {
                if (dragging || Busy || MenuOpen || HintBox.gameObject.activeSelf && !float.IsPositiveInfinity(hideHint)) return;
                cursorHint = b == Copy || b == Paste || b == Clear;
                HintBox.SetAsLastSibling();
                HintShown?.Invoke();
                HintBox.GetComponent<Image>().color = HintColor;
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

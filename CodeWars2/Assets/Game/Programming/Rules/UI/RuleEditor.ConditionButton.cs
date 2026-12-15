using System.Collections.Generic;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private readonly List<ConditionButton> conditionButtons = new();

        private void UpdateConditionButtons(Vector2 screen, float delta)
        {
            if (conditionButtons.Count == 0 || !Panel.gameObject.activeInHierarchy || reorderSource != null) return;

            bool inside = !MenuOpen && Contains((RectTransform)Rows.parent, screen);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Rows, screen, null, out var local);
            foreach (var button in conditionButtons) button.Update(local, inside, delta);
        }

        private sealed class ConditionButton
        {
            private readonly RectTransform first;
            private readonly RectTransform plus;
            private readonly List<(RectTransform Rect, Vector2 Open)> following = new();
            private float progress;

            internal ConditionButton(RectTransform rows, RectTransform first, RectTransform plus)
            {
                this.first = first;
                this.plus = plus;
                for (int i = plus.GetSiblingIndex() + 1; i < rows.childCount; i++)
                {
                    var item = (RectTransform)rows.GetChild(i);
                    following.Add((item, item.anchoredPosition));
                }
                Layout();
            }

            internal void Update(Vector2 local, bool inside, float delta)
            {
                // Only the first tile opens the button. Keep it open across the gap to the plus.
                var offset = local - first.anchoredPosition;
                float width = progress > 0 ? Step + Tile : Tile;
                bool hover = inside && offset.x >= 0 && offset.x <= width && offset.y <= 0 && offset.y >= -Tile;
                float next = Mathf.MoveTowards(progress, hover ? 1 : 0, delta / 0.16f);
                if (next == progress) return;
                progress = next;
                Layout();
            }

            private void Layout()
            {
                float reveal = Mathf.SmoothStep(0, 1, progress);
                plus.gameObject.SetActive(progress > 0);
                plus.localScale = new Vector3(reveal, 1, 1);
                var shift = Vector2.left * (Step * (1 - reveal));
                foreach (var item in following) item.Rect.anchoredPosition = item.Open + shift;
            }
        }
    }
}

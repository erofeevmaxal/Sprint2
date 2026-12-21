using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private readonly Dictionary<RuleLine, RectTransform> actionEnds = new();
        private RuleButton reorderSource;
        private RuleLine reorderLine;
        private RuleBlock reorderAction;
        private Vector2 reorderStart;
        private RuleButton preview;
        private Vector2 previewGrip;
        private float rowsEnd;
        private readonly List<Graphic> faded = new();
        private RuleButton insertion;

        private void BeginReorder(RuleButton source, RuleLine line, RuleBlock action, Vector2 screen)
        {
            if (Busy || dragging || (Current.Lines.Count < 2 && (action == null || line.Actions.Count < 2))) return;

            foreach (var (_, trash, tag) in rowDeletes)
            {
                trash.gameObject.SetActive(false);
                tag.gameObject.SetActive(true);
            }
            reorderSource = source;
            reorderLine = line;
            reorderAction = action;
            reorderStart = screen;
            Rows.parent.GetComponent<ScrollRect>().vertical = false;
        }

        private void UpdateReorder(Vector2 screen, bool held, bool released)
        {
            if (preview == null && Vector2.Distance(screen, reorderStart) >= 5)
            {
                reorderSource.Dragged = true;
                HideHint();
                Dismiss();
                CreatePreview();
                insertion = ButtonAt(Rows, 0, 0, 0, 0, "", Gold, null);
                insertion.image.sprite = null;
            }

            bool changed = false;
            if (preview != null)
            {
                var view = (RectTransform)Rows.parent;
                bool inside = Contains(view, screen);
                insertion.gameObject.SetActive(inside);
                preview.image.color = inside ? Active : Error;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screen, null, out var pointer);
                preview.Rect.localPosition = pointer - previewGrip;
                if (inside)
                {
                    if (held) ScrollAtEdge(view, screen);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(Rows, screen, null, out var local);
                    changed = PlaceAt(local, released);
                }
            }

            if (!held || released) CancelReorder();
            if (!changed) return;
            Changed();
            BlockPlaced?.Invoke();
        }

        private void CreatePreview()
        {
            const float pad = 3;
            int row = Current.Lines.IndexOf(reorderLine);
            float top = LineTop(row), bottom = LineTop(row + 1);
            var origin = reorderAction == null ? new Vector2(0, -top) : reorderSource.Rect.anchoredPosition;
            var size = reorderAction == null ? new Vector2(Rows.rect.width, bottom - top - 6) : reorderSource.Rect.sizeDelta;
            preview = ButtonAt(Root, 0, 0, size.x + pad * 2, size.y + pad * 2, "", Active, null);
            ButtonAt(preview.Rect, 2, 2, size.x + 2, size.y + 2, "", Ink, null);

            // Include the row number, labels and every wrapped action under the same grab point.
            origin += new Vector2(-pad, pad);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Rows, reorderStart, null, out var press);
            previewGrip = press - origin;
            foreach (RectTransform child in Rows)
            {
                if (!child.gameObject.activeSelf) continue;
                float y = -child.anchoredPosition.y;
                if (reorderAction == null ? y < top || y >= bottom : child != reorderSource.Rect) continue;

                var copy = Instantiate(child, preview.Rect);
                copy.anchoredPosition = child.anchoredPosition - origin;
                foreach (var graphic in child.GetComponentsInChildren<Graphic>())
                {
                    faded.Add(graphic);
                    graphic.canvasRenderer.SetAlpha(0.3f);
                }
            }
            foreach (var graphic in preview.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
        }

        private bool PlaceAt(Vector2 local, bool released)
        {
            if (reorderAction == null)
            {
                int index = LineInsertion(-local.y);
                return released && Reorder(Current.Lines, reorderLine, index);
            }

            int row = 0;
            while (row < Current.Lines.Count && -local.y >= LineTop(row + 1)) row++;
            var target = row == Current.Lines.Count ? null : Current.Lines[row];
            if (target == null || -local.y < 0 || target != reorderLine &&
                (Foundation || InCourse || !actionEnds.ContainsKey(target) ||
                 target.Predicate.OwnDeath && reorderAction.Kind != BlockKind.SendSignal))
            {
                insertion.gameObject.SetActive(false);
                preview.image.color = Error;
                return false;
            }

            int slot = ActionInsertion(local, target);
            if (!released) return false;
            if (target == reorderLine) return Reorder(target.Actions, reorderAction, slot);
            reorderLine.Actions.Remove(reorderAction);
            target.Actions.Insert(slot, reorderAction);
            return true;
        }

        private void ScrollAtEdge(RectTransform view, Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(view, screen, null, out var local);
            float speed = Mathf.Clamp01(1 - (local.y - view.rect.yMin) / 24)
                - Mathf.Clamp01(1 - (view.rect.yMax - local.y) / 24);
            float limit = Mathf.Max(0, Rows.rect.height - view.rect.height);
            Rows.anchoredPosition = new Vector2(Rows.anchoredPosition.x, Mathf.Clamp(Rows.anchoredPosition.y +
                speed * 360 * Time.unscaledDeltaTime, 0, limit));
        }

        private float LineTop(int index) => index == Current.Lines.Count
            ? rowsEnd : -tiles[Current.Lines[index].Test].Rect.anchoredPosition.y;

        // Dropping on a tile's center moves the dragged item past that tile in either direction.
        private int LineInsertion(float y)
        {
            int from = Current.Lines.IndexOf(reorderLine);
            int index = 0;
            while (index < Current.Lines.Count)
            {
                float middle = (LineTop(index) + LineTop(index + 1)) / 2 - 3;
                if (y < middle + (index < from ? 6 : -6)) break;
                index++;
            }

            insertion.Rect.sizeDelta = new Vector2(Rows.rect.width, 3);
            insertion.Rect.anchoredPosition = new Vector2(0, -Mathf.Max(0, LineTop(index) - 5));
            return index;
        }

        private int ActionInsertion(Vector2 local, RuleLine target)
        {
            var actions = target.Actions;
            int from = actions.IndexOf(reorderAction);
            int index = 0;
            foreach (var action in actions)
            {
                var pos = tiles[action].Rect.anchoredPosition;
                float middle = pos.x + Tile / 2 + (from < 0 ? 0 : index < from ? 6 : -6);
                if (local.y > pos.y + 2 || local.y > pos.y - Step + 2 && local.x < middle) break;
                index++;
            }

            Vector2 at = index < actions.Count ? tiles[actions[index]].Rect.anchoredPosition :
                actionEnds.TryGetValue(target, out var end) ? end.anchoredPosition :
                tiles[actions[^1]].Rect.anchoredPosition + Vector2.right * Step;
            insertion.Rect.sizeDelta = new Vector2(3, Tile);
            insertion.Rect.anchoredPosition = at - new Vector2(4, 0);
            return index;
        }

        private static bool Reorder<T>(List<T> items, T item, int index)
        {
            int from = items.IndexOf(item);
            if (index > from) index--;
            if (from == index) return false;
            items.RemoveAt(from);
            items.Insert(index, item);
            return true;
        }

        private void OnDisable() => CancelReorder();

        private void CancelReorder()
        {
            if (reorderSource == null) return;
            Rows.parent.GetComponent<ScrollRect>().vertical = true;
            foreach (var graphic in faded) graphic.canvasRenderer.SetAlpha(1);
            faded.Clear();
            if (preview != null)
            {
                Destroy(preview.gameObject);
                Destroy(insertion.gameObject);
                preview = insertion = null;
            }
            reorderSource = null;
            reorderLine = null;
            reorderAction = null;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private RuleButton reorderSource;
        private RuleLine reorderLine;
        private RuleBlock reorderAction;
        private Vector2 reorderStart;
        private RuleButton preview;
        private RuleButton insertion;

        private void BeginReorder(RuleButton source, RuleLine line, RuleBlock action, Vector2 screen)
        {
            if (Busy || dragging || (action == null ? Current.Lines.Count : line.Actions.Count) < 2) return;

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
                preview = Instantiate(reorderSource, Root);
                preview.image.raycastTarget = false;
                preview.Rect.pivot = Vector2.one * 0.5f;
                preview.Rect.localScale = Vector3.one * 0.9f;
                insertion = ButtonAt(Rows, 0, 0, 0, 0, "", Gold, null);
                insertion.image.sprite = null;
            }

            bool changed = false;
            if (preview != null)
            {
                var view = (RectTransform)Rows.parent;
                bool inside = Contains(view, screen);
                insertion.gameObject.SetActive(inside);
                preview.image.color = inside ? Teal : Error;
                RectTransformUtility.ScreenPointToWorldPointInRectangle(Root, screen, null, out var world);
                preview.Rect.position = world;
                preview.Rect.anchoredPosition += Vector2.up * 34;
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

        private bool PlaceAt(Vector2 local, bool released)
        {
            if (reorderAction == null)
            {
                int index = LineInsertion(-local.y);
                return released && Reorder(Current.Lines, reorderLine, index);
            }

            int slot = ActionInsertion(local);
            return released && slot >= 0 && Reorder(reorderLine.Actions, reorderAction, slot);
        }

        private void ScrollAtEdge(RectTransform view, Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(view, screen, null, out var local);
            float speed = Mathf.Clamp01(1 - (local.y - view.rect.yMin) / 24)
                - Mathf.Clamp01(1 - (view.rect.yMax - local.y) / 24);
            float limit = Mathf.Max(0, Rows.rect.height - view.rect.height);
            Rows.anchoredPosition = new Vector2(0, Mathf.Clamp(Rows.anchoredPosition.y +
                speed * 360 * Time.unscaledDeltaTime, 0, limit));
        }

        private float LineTop(int index) => index == Current.Lines.Count
            ? Rows.rect.height - Tile : -tiles[Current.Lines[index].Test].Rect.anchoredPosition.y;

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

        private int ActionInsertion(Vector2 local)
        {
            int row = Current.Lines.IndexOf(reorderLine);
            if (-local.y < LineTop(row) || -local.y >= LineTop(row + 1))
            {
                insertion.gameObject.SetActive(false);
                preview.image.color = Error;
                return -1;
            }

            var actions = reorderLine.Actions;
            int from = actions.IndexOf(reorderAction);
            int index = 0;
            foreach (var action in actions)
            {
                var pos = tiles[action].Rect.anchoredPosition;
                float middle = pos.x + Tile / 2 + (index < from ? 6 : -6);
                if (local.y > pos.y + 2 || local.y > pos.y - Step + 2 && local.x < middle) break;
                index++;
            }

            var at = tiles[actions[Mathf.Min(index, actions.Count - 1)]].Rect.anchoredPosition;
            if (index == actions.Count) at.x += Step;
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

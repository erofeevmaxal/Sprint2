using System.Collections.Generic;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private const float DeleteSize = 24;
        private readonly List<(RectTransform Number, RectTransform Trash, RuleButton Tag)> rowDeletes = new();

        private void AddRowDelete(RectTransform number, RuleButton tag, RuleLine line)
        {
            var trash = ButtonAt(number, 0, 0, DeleteSize, DeleteSize, "", Error, () =>
            {
                Current.Lines.Remove(line);
                Changed();
            }, "Clear").Rect;
            trash.anchorMin = trash.anchorMax = new Vector2(1, 0.5f);
            trash.pivot = new Vector2(0, 0.5f);
            trash.gameObject.SetActive(false);
            rowDeletes.Add((number, trash, tag));
        }

        private void UpdateRowDeletes(Vector2 screen, float delta)
        {
            if (rowDeletes.Count == 0 || !Panel.gameObject.activeInHierarchy) return;

            bool inside = !MenuOpen && !Busy && Contains((RectTransform)Rows.parent, screen);
            foreach (var (number, trash, tag) in rowDeletes)
            {
                bool open = trash.gameObject.activeSelf;
                if (!inside || !Contains(number, screen) && !Contains(trash, screen))
                {
                    if (open)
                    {
                        trash.gameObject.SetActive(false);
                        tag.gameObject.SetActive(true);
                    }
                    continue;
                }

                float width = Mathf.MoveTowards(open ? trash.localScale.x : 0, 1, delta / 0.13f);
                trash.localScale = new Vector3(width, 1, 1);
                if (!open)
                {
                    tag.gameObject.SetActive(false);
                    trash.gameObject.SetActive(true);
                }
            }
        }
    }
}

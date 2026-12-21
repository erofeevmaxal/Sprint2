using System;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private RuleButton updateAll;
        private Hash128 selectedVersion;
        internal event Action<int> UpdateRequested;

        private void CreateUpdateButton()
        {
            updateAll = ButtonAt(Panel, 132, 0, 150, 34, "Обновить у всех\nроботов",
                new Color32(24, 132, 72, 255), () => UpdateRequested?.Invoke(selected));
            var rect = updateAll.Rect;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(132, 9);
            updateAll.Caption.rectTransform.sizeDelta = new Vector2(146, 34);
            updateAll.Caption.resizeTextMaxSize = 13;
            updateAll.gameObject.SetActive(false);
        }

        internal bool UpdateCandidate(out int slot, out Hash128 version)
        {
            slot = selected;
            version = selectedVersion;
            return updateAll && Panel.gameObject.activeInHierarchy && Current.Error(book) == null;
        }

        internal void ShowUpdate(bool visible)
        {
            if (updateAll && updateAll.gameObject.activeSelf != visible)
            {
                updateAll.gameObject.SetActive(visible);
                if (visible) QueueHint(Tip.UpdateAll);
                else CancelHint(Tip.UpdateAll);
            }
        }
    }
}

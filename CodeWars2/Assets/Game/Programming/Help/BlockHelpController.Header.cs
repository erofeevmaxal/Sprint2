using UnityEngine;

namespace Sprint2.Programming.Help
{
    public sealed partial class BlockHelpController
    {
        private RectTransform viewModes;
        private Vector2 originalModeMinimum, originalModeMaximum, originalModePosition, originalModeSize;
        private bool compactHeader;

        private void CacheHeaderLayout()
        {
            viewModes = transform.Find("Header/ViewModes") as RectTransform;
            if (viewModes == null) return;
            originalModeMinimum = viewModes.anchorMin;
            originalModeMaximum = viewModes.anchorMax;
            originalModePosition = viewModes.anchoredPosition;
            originalModeSize = viewModes.sizeDelta;
        }

        private void ApplyHeaderLayout()
        {
            if (viewModes == null) return;
            bool compact = ((RectTransform)transform).rect.width < 760;
            if (compact == compactHeader) return;
            if (!compact) { RestoreHeaderLayout(); return; }
            compactHeader = true;
            viewModes.anchorMin = viewModes.anchorMax = Vector2.one;
            viewModes.anchoredPosition = new Vector2(originalModePosition.x, -43);
            viewModes.sizeDelta = new Vector2(originalModeSize.x, 24);
            foreach (RectTransform child in viewModes)
                child.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 24);
        }

        private void RestoreHeaderLayout()
        {
            if (viewModes == null || !compactHeader) return;
            compactHeader = false;
            viewModes.anchorMin = originalModeMinimum;
            viewModes.anchorMax = originalModeMaximum;
            viewModes.anchoredPosition = originalModePosition;
            viewModes.sizeDelta = originalModeSize;
            foreach (RectTransform child in viewModes)
                child.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, originalModeSize.y);
        }
    }
}

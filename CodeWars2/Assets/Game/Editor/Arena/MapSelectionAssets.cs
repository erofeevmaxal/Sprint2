using Sprint2.Programming;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    internal static class MapSelectionAssets
    {
        internal static void Configure(Transform image)
        {
            if (image.GetComponentInChildren<MapSelectionOverlay>(true) != null) return;

            var clip = Rect("MapSelections", image);
            Fill(clip);
            clip.SetAsFirstSibling();
            clip.gameObject.AddComponent<RectMask2D>();
            var layer = Rect("Marks", clip);
            Fill(layer);
            var overlay = layer.gameObject.AddComponent<MapSelectionOverlay>();
            overlay.raycastTarget = false;
            overlay.ShowSelections = VisibilityToggle(image);
        }

        private static Toggle VisibilityToggle(Transform parent)
        {
            var background = Box("ShowMapSelections", parent, Panel);
            var rect = background.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-10, -10);
            rect.sizeDelta = new Vector2(178, 26);
            background.sprite = Rounded;
            background.type = Image.Type.Sliced;

            var square = Box("Checkbox", rect, Line);
            square.raycastTarget = false;
            PlaceLeft(square.rectTransform, 7, 16);
            var check = MenuAssets.Label("Check", square.transform, "✓", 13, Vector2.zero, Vector2.zero, Accent);
            Fill(check.rectTransform);
            check.alignment = TextAnchor.MiddleCenter;
            check.raycastTarget = false;
            var label = MenuAssets.Label("Label", rect, "Показывать выделения", 13, Vector2.zero, Vector2.zero, Ink);
            PlaceLeft(label.rectTransform, 30, 145);
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;

            var toggle = background.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = background;
            toggle.graphic = check;
            toggle.isOn = true;
            return toggle;
        }

        private static void PlaceLeft(RectTransform rect, float left, float width)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 0.5f);
            rect.pivot = new Vector2(0, 0.5f);
            rect.sizeDelta = new Vector2(width, 16);
            rect.anchoredPosition = new Vector2(left, 0);
        }
    }
}

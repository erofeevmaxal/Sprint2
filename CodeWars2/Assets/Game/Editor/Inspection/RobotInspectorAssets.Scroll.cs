using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static partial class RobotInspectorAssets
    {
        private static ScrollRect MakeDetails(Transform parent)
        {
            var viewport = ProgrammingUiStyle.Box("Details", parent, ProgrammingUiStyle.Work);
            viewport.raycastTarget = true;
            viewport.rectTransform.anchorMin = Vector2.zero;
            viewport.rectTransform.anchorMax = Vector2.one;
            viewport.rectTransform.offsetMin = new Vector2(10, 54);
            viewport.rectTransform.offsetMax = new Vector2(-10, -50);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24;
            scroll.inertia = true;

            var content = ProgrammingUiStyle.Rect("Content", viewport.transform);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 18, 8, 10);
            layout.spacing = 5;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;

            var track = ProgrammingUiStyle.Box("Scrollbar", viewport.transform, ProgrammingUiStyle.Line);
            track.rectTransform.anchorMin = Vector2.right;
            track.rectTransform.anchorMax = Vector2.one;
            track.rectTransform.offsetMin = new Vector2(-6, 4);
            track.rectTransform.offsetMax = new Vector2(-2, -4);
            var handle = ProgrammingUiStyle.Box("Handle", track.transform, ProgrammingUiStyle.Muted);
            ProgrammingUiStyle.Fill(handle.rectTransform);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }
    }
}

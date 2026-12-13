using Sprint2.Training;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    public static partial class TrainingHudAssets
    {
        private static void BuildCourseList(TrainingHud hud, RectTransform dialog)
        {
            var area = Box("Lessons", dialog, Hex("0c1628")).rectTransform;
            Fill(area);
            area.offsetMin = new Vector2(14, 96);
            area.offsetMax = new Vector2(-14, -56);
            var scroll = hud.CourseScroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32;
            var view = scroll.viewport = Rect("Viewport", area);
            Fill(view);
            view.offsetMax = new Vector2(-13, 0);
            view.gameObject.AddComponent<RectMask2D>();

            var content = scroll.content = Rect("Content", view);
            content.anchorMin = Vector2.up;
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var stack = content.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.padding = new RectOffset(4, 3, 0, 5);
            stack.spacing = 3;
            stack.childControlWidth = stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var track = SurfaceBox("Scrollbar", area, Face, true);
            track.rectTransform.anchorMin = new Vector2(1, 0);
            track.rectTransform.anchorMax = Vector2.one;
            track.rectTransform.offsetMin = new Vector2(-11, 4);
            track.rectTransform.offsetMax = new Vector2(-3, -4);
            var handle = SurfaceBox("Handle", track.transform, LightBlue, true);
            Fill(handle.rectTransform);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            scroll.verticalScrollbar = bar;

            var header = hud.ChapterTemplate = Label("ChapterTemplate", content, "", 13, LightBlue);
            header.fontStyle = FontStyle.Bold;
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = 28;
            header.gameObject.SetActive(false);
            var button = Action("LessonTemplate", content, "", 15);
            button.gameObject.AddComponent<LayoutElement>().preferredHeight = 37;
            var row = hud.LessonTemplate = button.gameObject.AddComponent<TrainingLessonRow>();
            row.Button = button;
            row.Title = button.GetComponentInChildren<Text>();
            row.Title.fontStyle = FontStyle.Normal;
            row.Title.alignment = TextAnchor.MiddleLeft;
            row.Title.rectTransform.offsetMin = new Vector2(10, 0);
            row.Title.rectTransform.offsetMax = new Vector2(-61, 0);
            row.Status = Label("Status", button.transform, "", 12, Lime);
            row.Status.rectTransform.anchorMin = new Vector2(1, 0);
            row.Status.rectTransform.anchorMax = Vector2.one;
            row.Status.rectTransform.offsetMin = new Vector2(-60, 0);
            row.Status.rectTransform.offsetMax = new Vector2(-8, 0);
            row.Status.alignment = TextAnchor.MiddleCenter;
            row.gameObject.SetActive(false);
        }
    }
}

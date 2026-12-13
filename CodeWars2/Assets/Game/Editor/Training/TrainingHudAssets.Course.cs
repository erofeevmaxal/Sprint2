using Sprint2.Training;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    public static partial class TrainingHudAssets
    {
        private static void BuildPause(TrainingHud hud, RectTransform root)
        {
            var shade = Box("PauseOverlay", root, new Color(0.025f, 0.045f, 0.09f, 0.76f));
            Fill(shade.rectTransform);
            hud.Navigation = shade.gameObject;
            var dialog = SurfaceBox("PauseDialog", shade.transform, Surface, true).rectTransform;
            hud.CourseDialog = dialog;
            dialog.sizeDelta = new Vector2(510, 520);

            var title = Label("Title", dialog, "Уроки", 22, TextInk);
            title.fontStyle = FontStyle.Bold;
            Stretch(title.rectTransform, 16, 138, 12, 32);
            hud.Continue = Action("Continue", dialog, "Продолжить", 15, true);
            var resume = (RectTransform)hud.Continue.transform;
            resume.anchorMin = resume.anchorMax = resume.pivot = Vector2.one;
            resume.anchoredPosition = new Vector2(-14, -12);
            resume.sizeDelta = new Vector2(120, 34);

            BuildCourseList(hud, dialog);
            hud.PreviousLesson = FooterAction("Previous", dialog, "Назад", false, 52);
            hud.NextLesson = FooterAction("Next", dialog, "Вперёд", true, 52);
            hud.StartOver = FooterAction("First", dialog, "С начала", false, 12);
            hud.Exit = FooterAction("Exit", dialog, "В главное меню", true, 12);
            shade.gameObject.SetActive(false);
        }

        private static Button FooterAction(string name, RectTransform parent, string caption, bool right, float bottom)
        {
            var button = Action(name, parent, caption, 14);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(right ? 0.5f : 0, 0);
            rect.anchorMax = new Vector2(right ? 1 : 0.5f, 0);
            rect.offsetMin = new Vector2(right ? 3 : 14, bottom);
            rect.offsetMax = new Vector2(right ? -14 : -3, bottom + 34);
            return button;
        }
    }
}

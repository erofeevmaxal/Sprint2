using Sprint2.Match;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        public Text PlayText;
        public RectTransform FinishRoutes;
        public Button ToPractice, ToLessons;
        public Text ToPracticeText, ToLessonsText;

        private bool successSaved;
        private static bool PracticeIsNext => TrainingCourse.Next(TrainingSession.Chapter, TrainingSession.Exercise) is { } next &&
            TrainingCourse.Get(next.chapter, next.exercise).Task == CourseTask.PracticeMatch;

        private void BindCourseNavigation()
        {
            BindLessonIndex();
            Options.onClick.AddListener(() => SetNavigation(true));
            Continue.onClick.AddListener(() => SetNavigation(false));
            Exit.onClick.AddListener(TrainingSession.ExitToMenu);
            Play.onClick.AddListener(ContinueStep);
            FinishRoutes.gameObject.SetActive(false);
            ToPracticeText.text = "Пробная партия";
            ToLessonsText.text = "Дальше по курсу";
            ToPractice.onClick.AddListener(() =>
            {
                if (!navigating && TrainingSession.Stage == TrainingStage.Won)
                    TrainingSession.Visit(new CourseStep(TrainingCourse.ChapterCount - 1, 0));
            });
            ToLessons.onClick.AddListener(() =>
            {
                if (!navigating && TrainingSession.Stage == TrainingStage.Won) TrainingSession.NextExercise();
            });
        }

        private void ContinueStep()
        {
            if (navigating || ShowingResultMotion) return;
            if (TrainingSession.Practice)
            {
                ContinuePractice();
                return;
            }
            if (AdvanceObservation()) return;
            if (TrainingSession.Advanced && lastPhase == Phase.Contact)
            {
                if (world != null && world.IsCreated && !match.IsEmptyIgnoreFilter)
                    world.GetExistingSystemManaged<TrainingArenaSystem>().IntroduceContact(match.GetSingletonEntity());
                return;
            }
            if (TrainingSession.Advanced && arena.ExerciseFailed)
                TrainingSession.Retry(Controls.Editor.CopyCourseDraftForRetry());
            else
                TrainingSession.NextExercise();
        }

        private void RememberSuccess()
        {
            if (successSaved) return;
            successSaved = true;
            TrainingSession.CompleteExercise();
        }

        private float LayoutFinishRoutes(float width)
        {
            float longest = Mathf.Max(ToPracticeText.preferredWidth, ToLessonsText.preferredWidth);
            bool stack = longest + 18 > (width - 38) / 2;
            float rowHeight = stack ? 76 : 35;
            FinishRoutes.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rowHeight);
            FinishRoutes.anchoredPosition = new Vector2(0, 10 + rowHeight * FinishRoutes.pivot.y);
            var first = (RectTransform)ToPractice.transform;
            var second = (RectTransform)ToLessons.transform;
            first.anchorMin = stack ? new Vector2(0, 0.5f) : Vector2.zero;
            first.anchorMax = stack ? Vector2.one : new Vector2(0.5f, 1);
            first.offsetMin = stack ? new Vector2(0, 3) : Vector2.zero;
            first.offsetMax = stack ? Vector2.zero : new Vector2(-3, 0);
            second.anchorMin = stack ? Vector2.zero : new Vector2(0.5f, 0);
            second.anchorMax = stack ? new Vector2(1, 0.5f) : Vector2.one;
            second.offsetMin = stack ? Vector2.zero : new Vector2(3, 0);
            second.offsetMax = stack ? new Vector2(0, -3) : Vector2.zero;
            return rowHeight + 8;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        public RectTransform CourseDialog;
        public ScrollRect CourseScroll;
        public TrainingLessonRow LessonTemplate;
        public Text ChapterTemplate;
        public Button PreviousLesson, NextLesson, StartOver;

        private readonly List<TrainingLessonRow> lessonRows = new();
        private int currentRow;

        private void Start()
        {
            if (TrainingSession.TakeLessonIndexRequest()) SetNavigation(true);
        }

        private void BindLessonIndex()
        {
            PreviousLesson.onClick.AddListener(() => SelectAdjacent(-1));
            NextLesson.onClick.AddListener(() => SelectAdjacent(1));
            StartOver.onClick.AddListener(() =>
            {
                if (navigating) TrainingSession.Visit(new CourseStep(0, 0), restart: true);
            });
        }

        private void StartAt(CourseStep step)
        {
            if (!navigating) return;
            var here = CourseStep.Current;
            bool live = !successSaved && !arena.ExerciseFailed && !practiceResult.Counted;
            if (live && step.Chapter == here.Chapter && step.Exercise == here.Exercise && step.Stage == here.Stage)
            {
                SetNavigation(false);
                return;
            }
            TrainingSession.Visit(step, TrainingSession.Advanced ? Controls.Editor.CopyCourseDraftForRetry() : null);
        }

        private void SelectAdjacent(int offset)
        {
            int target = currentRow + offset;
            if (target >= 0 && target < lessonRows.Count) StartAt(lessonRows[target].Step);
        }

        private void PopulateCourseList()
        {
            int lastChapter = -1;
            foreach (var step in CourseStep.All())
            {
                if (step.Chapter != lastChapter)
                {
                    var header = Instantiate(ChapterTemplate, CourseScroll.content);
                    header.text = ChapterTitle(step.Chapter);
                    header.gameObject.SetActive(true);
                    lastChapter = step.Chapter;
                }
                var row = Instantiate(LessonTemplate, CourseScroll.content);
                row.Bind(step, StartAt, RevealRow);
                row.gameObject.SetActive(true);
                lessonRows.Add(row);
            }
        }

        private static string ChapterTitle(int chapter)
        {
            var first = TrainingCourse.Get(chapter, 0);
            return first.Task switch
            {
                CourseTask.Foundation => "Основы",
                CourseTask.Waypoint => "Движение и маршрут",
                CourseTask.Escort => "Союзники и соперники",
                CourseTask.ScoutHome => "Условия",
                CourseTask.TankShield => "Роботы и территория",
                CourseTask.Signal => "Сигналы и патруль",
                CourseTask.RangeGate => "Тактика",
                CourseTask.PracticeMatch => "Практика",
                _ => first.Title
            };
        }

        private string LessonProgress(int chapter, int number, int count)
        {
            // Reserve room for both buttons without shrinking the topic to fit.
            if (((RectTransform)transform).rect.width < 460)
                return chapter == 0 ? $"Шаг {number} из {count}" : $"Урок {number} из {count}";
            return $"{ChapterTitle(chapter)}   {number} из {count}";
        }

        private void OpenCourseList()
        {
            if (lessonRows.Count == 0) PopulateCourseList();
            var active = CourseStep.Current;
            for (int i = 0; i < lessonRows.Count; i++)
            {
                var item = lessonRows[i];
                bool currentStep = item.Step.Chapter == active.Chapter && item.Step.Exercise == active.Exercise &&
                    item.Step.Stage == active.Stage;
                if (currentStep) currentRow = i;
                item.Display(currentStep, TrainingSession.HasFinished(item.Step));
            }
            PreviousLesson.interactable = currentRow > 0;
            NextLesson.interactable = currentRow < lessonRows.Count - 1;
            SetCourseFocusOrder();
            SizeCourseDialog();
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(CourseScroll.content);
            CourseScroll.StopMovement();
            RevealRow((RectTransform)lessonRows[currentRow].transform);
            Continue.Select();
        }

        private void SizeCourseDialog()
        {
            Vector2 size = ((RectTransform)transform).rect.size - new Vector2(16, 16);
            CourseDialog.sizeDelta = Vector2.Min(new Vector2(510, 520), size);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (navigating && CourseDialog != null) SizeCourseDialog();
        }

        // Selecting a clipped row with the keyboard should scroll it fully into view.
        private void RevealRow(RectTransform row)
        {
            if (!navigating) return;
            var content = CourseScroll.content;
            float viewHeight = CourseScroll.viewport.rect.height;
            if (viewHeight <= 0) return;
            float top = -row.anchoredPosition.y - row.rect.height * (1 - row.pivot.y);
            float bottom = top + row.rect.height;
            float offset = content.anchoredPosition.y;
            if (top < offset + 5) offset = top - 5;
            else if (bottom > offset + viewHeight - 5) offset = bottom - viewHeight + 5;
            CourseScroll.StopMovement();
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Mathf.Max(0, content.rect.height - viewHeight)));
        }

        private void SetCourseFocusOrder()
        {
            var last = lessonRows[^1].Button;
            var previous = PreviousLesson.interactable ? PreviousLesson : NextLesson;
            var next = NextLesson.interactable ? NextLesson : PreviousLesson;
            for (int i = 0; i < lessonRows.Count; i++)
                Neighbours(lessonRows[i].Button, i > 0 ? lessonRows[i - 1].Button : Continue,
                    i + 1 < lessonRows.Count ? lessonRows[i + 1].Button : previous);
            Neighbours(Continue, Exit, lessonRows[currentRow].Button);
            Neighbours(PreviousLesson, last, StartOver, null, next);
            Neighbours(NextLesson, last, Exit, previous, null);
            Neighbours(StartOver, previous, Continue, null, Exit);
            Neighbours(Exit, next, Continue, StartOver, null);
        }

        private static void Neighbours(Selectable control, Selectable up, Selectable down,
            Selectable left = null, Selectable right = null)
        {
            control.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.Explicit, selectOnUp = up,
                selectOnDown = down, selectOnLeft = left, selectOnRight = right };
        }
    }
}

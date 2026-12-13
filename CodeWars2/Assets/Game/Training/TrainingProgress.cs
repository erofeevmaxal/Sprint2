using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sprint2.Training
{
    [Serializable]
    internal sealed class TrainingProgress
    {
        // Task names persist across chapter reordering. Old saves can retain retired task names.
        [SerializeField] private string nextLesson;
        [SerializeField] private bool selectedBookmark;
        [SerializeField] private TrainingStage firstMatchStep;
        [SerializeField] private int finishedSteps;
        public string RetreatTactic;
        [SerializeField] private List<string> completed = new();

        internal bool Started => !string.IsNullOrEmpty(nextLesson) || finishedSteps != 0 || completed?.Count > 0;

        internal bool Contains(int chapter, int exercise) => completed?.Contains(Id(chapter, exercise)) == true;

        internal void Select(CourseStep step)
        {
            nextLesson = Id(step.Chapter, step.Exercise);
            firstMatchStep = step.Stage;
            selectedBookmark = true;
        }

        internal bool HasFinished(CourseStep step) => Contains(step.Chapter, step.Exercise) ||
            step.IsFoundation && (finishedSteps & (1 << (int)step.Stage)) != 0;

        internal TrainingStage ResumeStage(int chapter, int exercise)
        {
            var step = new CourseStep(chapter, exercise, firstMatchStep);
            return selectedBookmark && step.IsFoundation && step.Valid ? firstMatchStep : TrainingStage.PlaceRobot;
        }

        internal void FinishStep(TrainingStage stage)
        {
            Select(new CourseStep(0, 0, stage));
            finishedSteps |= 1 << (int)stage;
            if (finishedSteps == (1 << (int)TrainingStage.Won) - 1) MarkComplete(0, 0);
        }

        private void MarkComplete(int chapter, int exercise)
        {
            completed ??= new List<string>();
            if (!Contains(chapter, exercise)) completed.Add(Id(chapter, exercise));
        }

        internal bool Complete(int chapter, int exercise)
        {
            if (ResumePoint() != (chapter, exercise)) return false;
            // The first match can be entered directly at the base fight. Its individual
            // steps are credited by FinishStep, including during later return visits.
            if (chapter != 0) MarkComplete(chapter, exercise);
            var next = TrainingCourse.Next(chapter, exercise) ?? (0, 0);
            nextLesson = Id(next.chapter, next.exercise);
            firstMatchStep = TrainingStage.PlaceRobot;
            selectedBookmark = false;
            return true;
        }

        internal (int chapter, int exercise) ResumePoint()
        {
            // Earlier saves allowed arbitrary chapter selection. Resume them from the first missing task.
            (int chapter, int exercise)? firstMissing = null, bookmark = null;
            for (int chapter = 0; chapter < TrainingCourse.ChapterCount; chapter++)
                for (int exercise = 0; exercise < TrainingCourse.ExerciseCount(chapter); exercise++)
                {
                    if (Id(chapter, exercise) == nextLesson) bookmark = (chapter, exercise);
                    if (!firstMissing.HasValue && !Contains(chapter, exercise)) firstMissing = (chapter, exercise);
                }
            // Completing the previous version wrapped the cursor to the beginning.
            if (!selectedBookmark && bookmark == (0, 0) && Contains(0, 0) && firstMissing.HasValue) return firstMissing.Value;
            return bookmark ?? firstMissing ?? (0, 0);
        }

        private static string Id(int chapter, int exercise) => TrainingCourse.Get(chapter, exercise).Task.ToString();
    }
}

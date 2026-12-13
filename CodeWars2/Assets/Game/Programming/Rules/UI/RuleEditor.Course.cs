using System;
using System.Collections.Generic;
using Sprint2.Match;
using Sprint2.Training;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private int courseChapter = -1, courseExercise = -1;
        private bool courseEditorOpened, courseRulesChanged = true;
        private readonly List<(bool qualifies, bool diagnostic)> qualifiedCourseSlots = new();
        private int readySlot = -1, priorityExampleSlot = -1;

        public int CoursePriorityExampleSlot
        {
            get { RefreshCourseQualifications(); return InCourse ? priorityExampleSlot : -1; }
        }
        public int SelectedCourseSlot => selected;

        public bool IsCoursePriorityExample(int slot)
        {
            RefreshCourseQualifications();
            return InCourse && slot >= 0 && slot < qualifiedCourseSlots.Count && qualifiedCourseSlots[slot].diagnostic;
        }

        // Dragging a ribbon can assign it without first opening that tab.
        public void FollowCourseAssignment(int slot)
        {
            if (!InCourse) return;
            if (selected != slot) Select(slot);
            FoldCourseDraft();
        }

        private bool InCourse => training && TrainingSession.Advanced;
        private CourseTask CourseTaskNow => TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise).Task;

        public bool CanRunCourseDraft(int slot) => InCourse && book != null && slot >= 0 && slot < ProgramCount &&
            book.Programs[slot].Error(book) == null;

        public bool MeetsCourseGoal(int slot)
        {
            RefreshCourseQualifications();
            return InCourse && slot >= 0 && slot < qualifiedCourseSlots.Count && qualifiedCourseSlots[slot].qualifies;
        }

        public int CourseReadySlot
        {
            get
            {
                RefreshCourseQualifications();
                return InCourse ? readySlot : -1;
            }
        }

        private void RefreshCourseQualifications()
        {
            if (!courseRulesChanged || !InCourse || book == null) return;
            courseRulesChanged = false;
            readySlot = priorityExampleSlot = -1;
            qualifiedCourseSlots.Clear();
            for (int i = 0; i < ProgramCount; i++)
            {
                bool qualifies = CourseRules.Matches(CourseTaskNow, book.Programs[i], book);
                bool diagnostic = CourseTaskNow == CourseTask.Guard && CoursePriorityLab.IsOriginal(book.Programs[i], book);
                qualifiedCourseSlots.Add((qualifies, diagnostic));
                if (qualifies && readySlot < 0) readySlot = i;
                if (priorityExampleSlot < 0 && diagnostic)
                    priorityExampleSlot = i;
            }
        }

        public string CopyCourseDraftForRetry() => InCourse && book != null &&
            courseChapter == TrainingSession.Chapter && courseExercise == TrainingSession.Exercise
            ? JsonUtility.ToJson(book) : null;

        private void UpdateCourse()
        {
            bool changed = courseChapter != TrainingSession.Chapter || courseExercise != TrainingSession.Exercise;
            if (changed)
            {
                courseChapter = TrainingSession.Chapter;
                courseExercise = TrainingSession.Exercise;
                priorityReview = courseEditorOpened = expanded = false;
                selected = 0;
                clipboard = null;
                Paste.interactable = false;
                CancelPick();
                book = ParseBook(TrainingSession.TakeRetryDraft());
                if (book == null)
                {
                    book = new RuleBook();
                    book.Add();
                    if (CourseTaskNow is CourseTask.Patrol or CourseTask.Guard or CourseTask.TankShield or CourseTask.PatrolDefense or CourseTask.FiringPosition)
                    {
                        book.Place((Vector2)TrainingArena.WaypointA);
                        if (CourseTaskNow is CourseTask.Patrol or CourseTask.PatrolDefense or CourseTask.Guard)
                            book.Place((Vector2)TrainingArena.WaypointB);
                        if (CourseTaskNow == CourseTask.Guard)
                            CoursePriorityLab.Seed(book.Programs[0], book.Points[0].Id, book.Points[1].Id);
                    }
                }
                Rows.anchoredPosition = Vector2.zero;
                Rail.anchoredPosition = Vector2.zero;
                RebuildPins();
                Refresh();
            }

        }

        public void OpenCourseDraft()
        {
            if (!InCourse || book == null || courseEditorOpened) return;
            UpdateCourse();
            courseEditorOpened = true;
            Show(true);
        }

        public void FoldCourseDraft()
        {
            if (InCourse && courseEditorOpened) Show(false);
        }

        private bool CourseChoice(BlockKind kind) => kind switch
        {
            BlockKind.Nearby => TrainingSession.Chapter >= 2,
            BlockKind.Retreat => TrainingSession.Chapter > 2 || (TrainingSession.Chapter == 2 && courseExercise >= 1),
            BlockKind.Explore => TrainingSession.Chapter >= 3,
            BlockKind.Patrol or BlockKind.Wait => TrainingSession.Chapter > 1 || courseExercise >= 1,
            BlockKind.AtPoint or BlockKind.Stop => TrainingSession.Chapter > 1 || courseExercise >= 2,
            _ => true
        };

        private Vector2 CoursePoint(Vector2 at)
        {
            if (!InCourse || CourseTaskNow is not (CourseTask.Waypoint or CourseTask.Guard or
                CourseTask.Patrol or CourseTask.PatrolDefense or CourseTask.TankShield or CourseTask.FiringPosition)) return at;

            var a = (Vector2)TrainingArena.WaypointA;
            if (Vector2.Distance(at, a) <= CourseRules.MarkerTolerance) return a;
            var b = (Vector2)TrainingArena.WaypointB;
            bool usesB = CourseTaskNow is CourseTask.Patrol or CourseTask.PatrolDefense;
            return usesB && Vector2.Distance(at, b) <= CourseRules.MarkerTolerance ? b : at;
        }
    }
}

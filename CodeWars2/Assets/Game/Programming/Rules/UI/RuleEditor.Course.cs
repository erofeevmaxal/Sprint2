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
        private int draftVertexCount = -1;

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
                    if (ProvidesA) book.Place((Vector2)TrainingArena.WaypointA);
                    if (ProvidesB) book.Place((Vector2)TrainingArena.WaypointB);
                    if (CourseTaskNow == CourseTask.Guard)
                        CoursePriorityLab.Seed(book.Programs[0], book, book.Points[0].Id, book.Points[1].Id);
                }
                Rows.anchoredPosition = Vector2.zero;
                Rail.anchoredPosition = Vector2.zero;
                RebuildPins();
                Refresh();
            }

            // Drawing and undoing a vertex do not save the book until the path is confirmed.
            int vertices = draftPath?.Vertices.Count ?? -1;
            if (draftVertexCount == vertices) return;
            draftVertexCount = vertices;
            LessonRevision++;
            if (draftPath != null && CourseTaskNow is (CourseTask.Patrol or CourseTask.PatrolDefense))
            {
                if (CourseRules.DrawnRoute(draftPath, book)) MarkTrainingChoice(finishPath);
                else if (vertices > 0 && !CourseRules.StartsAtA(draftPath, book)) MarkTrainingChoice(undoVertex);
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

        private bool CourseChoice(BlockKind kind)
        {
            if (CourseTaskNow == CourseTask.Waypoint) return kind is BlockKind.Always or BlockKind.Move;
            if (CourseTaskNow == CourseTask.Turn) return kind is BlockKind.Always or BlockKind.Turn or BlockKind.Shoot;
            if (CourseTaskNow == CourseTask.Direct) return kind is BlockKind.Always or BlockKind.Move;
            if (CourseTaskNow == CourseTask.Patrol) return kind is BlockKind.Always or BlockKind.Move or BlockKind.Wait;

            return kind switch
            {
                BlockKind.Signal or BlockKind.SendSignal or BlockKind.Died => courseChapter >= 5,
                BlockKind.Zone or BlockKind.Health => courseChapter >= 4,
                BlockKind.Damaged or BlockKind.Paint => courseChapter >= 3,
                BlockKind.Enemy or BlockKind.Retreat => courseChapter >= 2,
                _ => true
            };
        }

        private bool ProvidesB => CourseTaskNow is CourseTask.Patrol or CourseTask.PatrolDefense or CourseTask.Guard;
        private bool ProvidesA => ProvidesB || CourseTaskNow is CourseTask.Direct or CourseTask.ScoutHome or
            CourseTask.FiringPosition or CourseTask.Send or CourseTask.Reinforcement;

        // Exercise markers double as drawing handles. The player can still edit their own points.
        private bool FixedCourseMarker(Waypoint marker) => InCourse && !marker.IsObject &&
            (ProvidesA && marker.Name == "А" && marker.Position == (Vector2)TrainingArena.WaypointA ||
             ProvidesB && marker.Name == "Б" && marker.Position == (Vector2)TrainingArena.WaypointB);

        private Vector2 CoursePoint(Vector2 at)
        {
            if (!InCourse) return at;
            var a = (Vector2)TrainingArena.WaypointA;
            if ((ProvidesA || CourseTaskNow == CourseTask.Waypoint) &&
                Vector2.Distance(at, a) <= CourseRules.MarkerTolerance) return a;
            var b = (Vector2)TrainingArena.WaypointB;
            return ProvidesB && Vector2.Distance(at, b) <= CourseRules.MarkerTolerance ? b : at;
        }

        public bool LessonPathTarget(out Vector2 point, out string label)
        {
            point = default;
            label = null;
            if (!InCourse || draftPath == null || CourseTaskNow is not (CourseTask.Patrol or CourseTask.PatrolDefense))
                return false;

            bool start = draftPath.Vertices.Count == 0;
            if (!start && (!CourseRules.StartsAtA(draftPath, book) || CourseRules.DrawnRoute(draftPath, book))) return false;
            point = start ? (Vector2)TrainingArena.WaypointA : (Vector2)TrainingArena.WaypointB;
            label = start ? "Начало пути" : "Конец пути";
            return true;
        }
    }
}

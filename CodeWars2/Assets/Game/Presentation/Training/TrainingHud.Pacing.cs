using Sprint2.Match;
using UnityEngine;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private enum Observation { None, Foundation, Hazard, Priority, Result }
        private Observation observation;
        private bool hazardReviewed;
        private int reviewedExampleAttempt;
        private float? previousTimeScale;

        // A hit can be registered before the paint, recoil or reflected shot finishes moving.
        // Leave the field in motion, ease to a stop, then let the player choose when to continue.
        private const float ResultSeconds = 1.6f;
        private float motionLeft, motionRate;
        private bool ShowingResultMotion => motionLeft > 0;
        private bool HoldingObservation => observation != Observation.None;

        private void Observe(Observation reason, bool finishMotion = true)
        {
            if (finishMotion)
            {
                motionRate = Mathf.Min(0.45f, PlaybackRate());
                motionLeft = ResultSeconds;
            }
            observation = reason;
            RefreshClock();
        }

        private void UpdateResultMotion(float delta)
        {
            if (!ShowingResultMotion) return;
            // Do not count a stalled frame or time spent in the lesson list as viewing time.
            motionLeft = Mathf.Max(0, motionLeft - Mathf.Min(delta, 0.1f));
            RefreshClock();
        }

        private void RefreshClock()
        {
            if (!Application.isPlaying) return;
            if (!TrainingSession.Active || !isActiveAndEnabled) ReleaseClock();
            else SetClockRate(PlaybackRate());
        }

        private float PlaybackRate()
        {
            if (navigating || PracticeEditorOpen) return 0;
            if (ShowingResultMotion)
                return motionRate * Mathf.SmoothStep(0, 1, motionLeft / ResultSeconds);
            if (HoldingObservation) return 0;
            if (!TrainingSession.Guided) return 1;

            if (!TrainingSession.Advanced)
                return TrainingSession.Stage switch
                {
                    TrainingStage.AssignRule or TrainingStage.PaintWall or TrainingStage.PushWall => 0.4f,
                    TrainingStage.Rescue or TrainingStage.DefeatRobot or TrainingStage.DestroyBase => 0.5f,
                    _ => 1
                };

            if (lastPhase is not (Phase.Assign or Phase.Observe or Phase.Contact)) return 1;
            // Start slowing down before the drop, not after the first shot has already landed.
            return TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise).Task switch
            {
                CourseTask.Ram or CourseTask.HeavySplash or CourseTask.SprayFan or CourseTask.TankShield or
                CourseTask.ScoutAll or CourseTask.Reinforcement or CourseTask.Turn => 0.3f,
                CourseTask.TerritoryClock => 1,
                CourseTask.Patrol or CourseTask.PatrolDefense or CourseTask.Guard or CourseTask.ReserveShot => 0.75f,
                _ => 0.55f
            };
        }

        private void SetClockRate(float rate)
        {
            if (rate == 1) { ReleaseClock(); return; }
            previousTimeScale ??= Time.timeScale;
            float speed = previousTimeScale.Value * rate;
            if (Time.timeScale != speed) Time.timeScale = speed;
        }

        private void ReleaseClock()
        {
            if (!previousTimeScale.HasValue) return;
            Time.timeScale = previousTimeScale.Value;
            previousTimeScale = null;
        }

        private void OnEnable() => RefreshClock();
        private void OnDisable() => ReleaseClock();

        private void UpdateFoundation(MatchState state)
        {
            var stage = TrainingSession.Stage;
            if (stage != displayedStage)
            {
                displayedStage = stage;
                RefreshClock();
                if (stage != TrainingSession.EntryStage && stage is (TrainingStage.Rescue or TrainingStage.DefeatRobot))
                    FrameArena(smooth: true);
            }
            if (stage == TrainingStage.Won) return;
            if (observation != Observation.None)
            {
                if (stage == TrainingStage.DestroyBase && !ShowingResultMotion)
                {
                    TrainingSession.AdvanceFirstMatch();
                    RememberSuccess();
                }
                return;
            }
            if (stage == TrainingStage.Rescue && arena.HazardHit && !hazardReviewed)
            {
                Observe(Observation.Hazard);
                return;
            }
            if (!CanAdvance(stage, state)) return;

            // Assignment and its first shots are one continuous action.
            if (stage == TrainingStage.AssignRule) TrainingSession.AdvanceFirstMatch();
            else Observe(Observation.Foundation, stage is not (TrainingStage.PlaceRobot or TrainingStage.CreateRule));
        }

        private bool AdvanceObservation()
        {
            if (observation is Observation.None or Observation.Result) return false;
            var previous = observation;
            observation = Observation.None;
            if (previous == Observation.Hazard) hazardReviewed = true;
            else if (previous == Observation.Foundation) TrainingSession.AdvanceFirstMatch();
            else if (previous == Observation.Priority)
            {
                reviewedExampleAttempt = arena.Attempt;
                Controls.Editor.SetPriorityReview(true);
                int slot = Controls.Editor.CoursePriorityExampleSlot;
                Controls.Editor.ReopenCourseDraft(slot >= 0 ? slot : 0);
            }
            RefreshClock();
            if (TrainingSession.Advanced) UpdateExerciseCard();
            else UpdateCard();
            return true;
        }

        private void CheckCourseObservation()
        {
            if (!prepared || observation != Observation.None || navigating) return;
            if (arena.ExerciseComplete || arena.ExerciseFailed) Observe(Observation.Result);
            else if (arena.PriorityExampleRunning && arena.PriorityMistakeSeen && reviewedExampleAttempt != arena.Attempt)
                Observe(Observation.Priority);
        }
    }
}

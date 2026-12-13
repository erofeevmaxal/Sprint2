using Sprint2.Match;
using UnityEngine;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private enum Observation { None, Foundation, Hazard, Route, Priority }
        private Observation observation;
        private bool hazardReviewed;
        private int coursePass, lastMilestone, reviewedExampleAttempt;
        private string stillFrame = "";
        private float? previousTimeScale;

        private bool HoldingObservation => observation != Observation.None ||
            (prepared && (TrainingSession.Practice ? practiceResult.Counted : TrainingSession.Advanced ? arena.ExerciseComplete || arena.ExerciseFailed :
                TrainingSession.Stage == TrainingStage.Won));
        private bool ClockHeld => navigating || HoldingObservation || lastPhase == Phase.Predict;

        private void RefreshClock()
        {
            if (!Application.isPlaying) return;
            if (!TrainingSession.Active || !isActiveAndEnabled)
                ReleaseClock();
            else SetClockRate(PlaybackRate());
        }

        private float PlaybackRate()
        {
            if (ClockHeld || PracticeEditorOpen) return 0;
            if (!TrainingSession.Advanced || lastPhase is not (Phase.Assign or Phase.Observe)) return 1;
            // Arm slow motion before the drop so even the first frame of a short impact can be seen.
            var task = TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise).Task;
            return task is CourseTask.Ram or CourseTask.HeavySplash or CourseTask.SprayFan ? 0.2f : 1;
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

        private void Hold(Observation reason, string text)
        {
            observation = reason;
            stillFrame = text;
            RefreshClock();
        }

        private void UpdateFoundation(MatchState state)
        {
            var stage = TrainingSession.Stage;
            if (stage != displayedStage)
            {
                displayedStage = stage;
                FrameArena();
            }
            if (stage == TrainingStage.Won) { RememberSuccess(); RefreshClock(); return; }
            if (observation != Observation.None) return;
            if (stage == TrainingStage.Rescue && arena.HazardHit && !hazardReviewed)
            {
                Hold(Observation.Hazard, "Робот теряет здоровье. Куда его отвести?");
                return;
            }
            if (!CanAdvance(stage, state)) return;
            switch (stage)
            {
                case TrainingStage.PlaceRobot:
                    Hold(Observation.Foundation, "Робот на поле. Без программы он стоит.");
                    break;
                case TrainingStage.CreateRule:
                    Hold(Observation.Foundation, "Врагов пока нет. Что сделает «Всегда → Стрелять»?");
                    break;
                case TrainingStage.PaintWall:
                    Hold(Observation.Foundation, "Стена получила синий заряд. Теперь она может красить землю.");
                    break;
                case TrainingStage.PushWall:
                    Hold(Observation.Foundation, $"За стеной появилось синих клеток: {arena.PaintedCells}.");
                    break;
                case TrainingStage.Rescue:
                    Hold(Observation.Foundation, "Робот на своей краске. Здоровье больше не падает.");
                    break;
                case TrainingStage.DefeatRobot:
                    Hold(Observation.Foundation, "Враг исчез. Какая строка включится теперь?");
                    break;
                default:
                    AdvanceFoundation();
                    break;
            }
        }

        private void AdvanceFoundation()
        {
            TrainingSession.AdvanceFirstMatch();
            if (TrainingSession.Stage == TrainingStage.Won) RememberSuccess();
        }

        private bool AdvanceObservation()
        {
            var previous = observation;
            if (previous == Observation.None) return false;
            if (HasFoundationQuestion && foundationAnswer < 0) return true;
            observation = Observation.None;
            if (previous == Observation.Hazard) hazardReviewed = true;
            else if (previous == Observation.Foundation) AdvanceFoundation();
            else if (previous == Observation.Priority)
            {
                reviewedExampleAttempt = arena.Attempt;
                Controls.Editor.SetPriorityReview(true);
                int slot = Controls.Editor.CoursePriorityExampleSlot;
                Controls.Editor.ReopenCourseDraft(slot >= 0 ? slot : 0);
            }
            foundationAnswer = -1;
            RefreshClock();
            if (TrainingSession.Advanced) UpdateExerciseCard();
            else UpdateCard();
            return true;
        }

        private void CheckCourseObservation(CourseTask task)
        {
            if (observation != Observation.None || navigating || arena.ExerciseComplete || arena.ExerciseFailed) return;
            if (coursePass != arena.Attempt)
            {
                coursePass = arena.Attempt;
                lastMilestone = 0;
            }
            if (arena.PriorityExampleRunning && arena.PriorityMistakeSeen && reviewedExampleAttempt != arena.Attempt)
            {
                Hold(Observation.Priority, "Танк проехал пост. Первым сработал обычный патруль.");
                return;
            }
            if (!arena.CourseProgramQualified || arena.StageProgress <= lastMilestone) return;
            lastMilestone = arena.StageProgress;
            string sight = (task, lastMilestone) switch
            {
                (CourseTask.Patrol, 1) => "Первая метка пройдена. Следующая точка — Б.",
                (CourseTask.Patrol, 2) => "Танк у Б. Теперь начинается ожидание.",
                (CourseTask.PatrolDefense, 2) => "На маршруте появился красный робот. Понаблюдай за сменой правила.",
                (CourseTask.RangeGate, 2) => "Враг пересёк границу трёх клеток. Проследи, какая строка сменит остановку.",
                (CourseTask.ReserveShot, 1) => "Тяжёлый начинает с пустым запасом стамины. Дай ему время зарядиться.",
                (CourseTask.ReserveShot, 2) => "Первое попадание. Стамины уже хватает, но орудие ещё перезаряжается.",
                (CourseTask.FiringPosition, 1) => "На красной земле обычный робот пропустил выстрел. Следом в строке стоит движение к А.",
                (CourseTask.FiringPosition, 3) => "Попадание с синей позиции. Продолжи, чтобы увидеть второй выстрел той же программы.",
                (CourseTask.FiringPosition, 2) => "Робот на синей земле. Сейчас строка начнётся снова.",
                (CourseTask.ScoutAll, 1) => "Одна сторона исследована. Вторая ещё впереди.",
                _ => null
            };
            if (sight != null) Hold(Observation.Route, sight);
        }
    }
}

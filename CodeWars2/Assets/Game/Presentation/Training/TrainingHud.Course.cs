using Sprint2.Match;
using UnityEngine.UI;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        public Text PlayText;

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
            FirstChoice.onClick.AddListener(() => ChooseAnswer(0));
            SecondChoice.onClick.AddListener(() => ChooseAnswer(1));
        }

        private void ContinueStep()
        {
            if (navigating) return;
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
    }
}

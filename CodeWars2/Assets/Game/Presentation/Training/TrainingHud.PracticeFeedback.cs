using UnityEngine;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private string practiceInputMessage;
        private float practiceInputUntil;

        private string PracticeInputFeedback => Time.unscaledTime < practiceInputUntil ? practiceInputMessage : null;

        internal static void ReportPracticeInput(string message)
        {
            if (current == null || !TrainingSession.Practice) return;
            current.practiceInputMessage = message;
            current.practiceInputUntil = Time.unscaledTime + 4;
            if (current.practiceRound.Started)
                current.practiceCoach.WatchAction(current.practiceTime);
        }
    }
}

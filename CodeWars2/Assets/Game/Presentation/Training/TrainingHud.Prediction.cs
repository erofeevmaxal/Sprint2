using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        public RectTransform Answers;
        public Button FirstChoice, SecondChoice;
        public Text FirstChoiceText, SecondChoiceText;
        private int choice = -1, originalChoice = -1, foundationAnswer = -1;
        private bool predictingOriginal;

        public static bool NeedsPrediction(int slot)
        {
            if (!TrainingSession.Advanced || !current || !current.prepared || slot < 0) return false;
            var editor = current.Controls.Editor;
            if (editor.MeetsCourseGoal(slot)) return current.choice < 0;
            return editor.IsCoursePriorityExample(slot) && current.originalChoice < 0;
        }

        private bool HasFoundationQuestion => !TrainingSession.Advanced &&
            (observation == Observation.Hazard || (observation == Observation.Foundation &&
              TrainingSession.Stage is (TrainingStage.CreateRule or TrainingStage.DefeatRobot)));

        private (string left, string right, int correct, string outcome) FoundationQuestion => TrainingSession.Stage switch
        {
            TrainingStage.CreateRule => ("Сразу выстрелит", "Будет ждать врага", 0, "«Всегда» срабатывает даже без видимой цели."),
            TrainingStage.Rescue => ("На красную", "На синюю", 1, "На своей краске робот в безопасности."),
            _ => ("Вижу врага", "Всегда", 1, "Цели больше нет. Теперь подходит вторая строка.")
        };

        private void ChooseAnswer(int answer)
        {
            if (navigating) return;
            if (TrainingSession.Advanced && lastPhase == Phase.Role && arena.ExerciseComplete)
            {
                roleChoice = answer;
                UpdateExerciseCard();
                return;
            }
            if (HasFoundationQuestion)
            {
                if (foundationAnswer >= 0) return;
                foundationAnswer = answer;
                UpdateCard();
                return;
            }
            if (lastPhase != Phase.Predict || !TrainingSession.Advanced) return;
            if (predictingOriginal) originalChoice = answer;
            else choice = answer;
            UpdateExerciseCard();
        }

        private static string PredictionResult(int answer, int correct, string outcome) =>
            (answer == correct ? "Верно. " : "Обрати внимание. ") + outcome;

        private void DisplayAnswers(bool show, string first = "", string second = "")
        {
            if (show)
            {
                if (FirstChoiceText.text != first) FirstChoiceText.text = first;
                if (SecondChoiceText.text != second) SecondChoiceText.text = second;
            }
            if (Answers.gameObject.activeSelf != show) Answers.gameObject.SetActive(show);
        }
    }
}

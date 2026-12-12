using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Tutorial
{
    public sealed partial class TutorialPanel
    {
        private bool showingPractice;
        private int practiceSlot = -1;
        private TutorialExercise practiceExercise;

        private const string PracticeIntroduction =
            "Выбери упражнение кнопкой «Начать…». Оно добавит новую вкладку; остальные программы сохранятся. "
            + "Затем вручную размести обычного робота (Common) на свободной клетке своего цвета "
            + "и перетащи название новой вкладки на него. Панель отметит пять проверок по ходу выполнения.\n\n"
            + "«Стрелок»: start пустой; в update — атака и ожидание 1 секунду. "
            + "Робот стреляет вперёд, когда хватает стамины и закончилась перезарядка.\n\n"
            + "«Короткий обход»: в start четыре раза повторяются движение на 1 клетку и поворот на 90°. "
            + "В update — ожидание 1 секунду. Для маршрута нужно свободное место внутри своей территории, вдали от стен.\n\n"
            + "Раунд продолжает идти во время практики. Подсказка внизу поможет, если упражнение прервётся.";

        internal void ShowPractice(TutorialPracticeState state)
        {
            int slot = state.HasExercise ? state.Slot : -1;
            bool resetScroll = !showingPractice || practiceSlot != slot
                || (state.HasExercise && practiceExercise != state.Exercise);
            showingPractice = true;
            practiceSlot = slot;
            practiceExercise = state.Exercise;

            string exercise = state.Exercise == TutorialExercise.Shooter ? "Стрелок" : "Короткий обход";
            SetText(Title, state.HasExercise ? "Практика: " + exercise : "Практика с программами");
            string body = state.HasExercise ? state.Body : PracticeIntroduction;
            if (!string.IsNullOrEmpty(state.Hint)) body += "\n\nПодсказка: " + state.Hint;
            SetText(Body, body);
            SetText(Progress, $"Проверки: {state.CompletedSteps} / {state.TotalSteps}");
            SetText(Status, state.Hint);
            Back.interactable = true;
            Caption(Back, "К шагам");
            Next.gameObject.SetActive(state.HasExercise);
            Caption(Next, "Повторить");
            Caption(Examples, "Примеры");
            Caption(Practice, "Практика");
            Shooter.gameObject.SetActive(true);
            Route.gameObject.SetActive(true);
            Caption(Shooter, "Начать «Стрелок»");
            Caption(Route, "Начать «Обход»");

            if (!resetScroll) return;
            Canvas.ForceUpdateCanvases();
            BodyScroll.verticalNormalizedPosition = 1;
        }

        private static void Caption(Button button, string value) =>
            SetText(button.GetComponentInChildren<Text>(true), value);

        private static void SetText(Text label, string value)
        {
            if (label.text != value) label.text = value;
        }
    }
}

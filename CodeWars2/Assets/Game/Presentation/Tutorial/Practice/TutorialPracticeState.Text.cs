namespace Sprint2.Presentation.Tutorial
{
    public sealed partial class TutorialPracticeState
    {
        private string AssignmentHint => $"Перетащи название вкладки «{ProgramName}» на своего обычного робота. Нужен новый запуск после начала проверки.";

        public string Body
        {
            get
            {
                if (!HasExercise)
                    return "Выбери учебную программу. Она добавится в новую вкладку, а проверка будет ждать её назначения обычному роботу. Проверяются исходные версии примеров; изменённые программы можно исследовать самостоятельно.";

                string text = "Проверяем вкладку «" + ProgramName + "».\n\n"
                    + Row(true, "Учебная программа добавлена")
                    + Row(assigned, "Новое назначение обычному роботу замечено");
                if (Exercise == TutorialExercise.Shooter)
                    text += Row(attacks > 0, "Новая атака замечена")
                        + Row(sawWait, "Робот выполняет ожидание")
                        + Row(attacks >= 3, $"Наблюдены три новые атаки ({System.Math.Min(attacks, 3)}/3)")
                        + "\nПроверяется программа «Атака → Ждать 1 секунду». Считаются только атаки, замеченные после начала наблюдения.";
                else
                    text += Row(routeStarted, "Выполнение маршрута подтверждено")
                        + Row(routeFinished, "Четыре движения и поворота завершены")
                        + Row(finalWait, "После маршрута робот ожидал неподвижно секунду")
                        + "\nАвтопроверка следит за исполнением четырёх повторений «Ехать 1 → Повернуть 90°» и переходом к ожиданию. Столкновения и внешние толчки могут изменить форму пути и конечную позицию.";
                if (Status == TutorialPracticeStatus.Interrupted)
                    text += "\n\nПопытка прервана. «Повторить» начнёт новую проверку этой вкладки; затем назначь её роботу ещё раз.";
                return text;
            }
        }

        private static string Row(bool done, string text) => (done ? "[готово] " : "[ ] ") + text + "\n";
    }
}

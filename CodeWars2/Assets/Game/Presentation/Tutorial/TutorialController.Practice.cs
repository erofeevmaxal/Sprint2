namespace Sprint2.Presentation.Tutorial
{
    public sealed partial class TutorialController
    {
        private readonly TutorialPracticeReader practiceReader = new();
        private readonly TutorialPracticeState practiceState = new();
        private UnityEngine.UI.Button practiceTab;
        private bool practice;

        public TutorialPracticeState PracticeState => practiceState;

        private void TogglePractice()
        {
            practice = !practice;
            examples = false;
            RefreshPage();
        }

        private void UpdatePractice()
        {
            // Observation continues when the player opens the reference or closes this panel.
            if (practiceState.Active)
            {
                int slot = PracticeSlot();
                if (slot < 0)
                    practiceState.Interrupt("Учебная вкладка удалена. Начни новое упражнение кнопкой «Начать».");
                else
                {
                    practiceState.UpdateProgramTab(slot, Editor.ProgramName(slot));
                    practiceState.Observe(practiceReader.Read());
                }
            }
            if (opened && practice) Panel.ShowPractice(practiceState);
        }

        private void RetryPractice()
        {
            int slot = PracticeSlot();
            if (slot < 0)
            {
                feedback = "Учебная вкладка удалена. Нажми «Начать», чтобы добавить новую.";
                return;
            }
            var frame = practiceReader.Read();
            if (!frame.Ready || !frame.Running || frame.Finished)
            {
                feedback = "Дождись начала раунда, затем повтори упражнение.";
                return;
            }
            practiceState.UpdateProgramTab(slot, Editor.ProgramName(slot));
            practiceState.Retry(frame);
            feedback = null;
            Panel.ShowPractice(practiceState);
        }

        private int PracticeSlot() => practiceTab == null ? -1 : System.Array.IndexOf(Editor.UnitButtons, practiceTab);
    }
}

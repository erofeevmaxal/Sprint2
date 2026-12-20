using UnityEngine.UI;

namespace Sprint2.Presentation.Menu
{
    public sealed partial class StartMenuView
    {
        public Button SandboxModeButton;
        public Button SoloPlayButton;
        public Text SoloModeDescription;

        private enum SoloMode { Standard, Sandbox }
        private SoloMode selectedMode = SoloMode.Standard;

        private void SelectMode(SoloMode mode)
        {
            selectedMode = mode;
            StyleMode(StandardModeButton, mode == SoloMode.Standard);
            StyleMode(SandboxModeButton, mode == SoloMode.Sandbox);
            SoloModeDescription.text = mode switch
            {
                SoloMode.Standard => "Играй за синих против бота. Размещай роботов и назначай им программы.",
                _ => "Управляй обеими командами. Проверяй программы и взаимодействия роботов без бота."
            };
        }

        private void StyleMode(Button button, bool selected)
        {
            button.image.color = selected ? SoloPlayButton.image.color : IdleColor;
            button.GetComponentInChildren<Text>().color = selected
                ? SoloPlayButton.GetComponentInChildren<Text>().color
                : SoloModeDescription.color;
        }

        private void StartSelectedMode()
        {
            StartMatch(false, sandbox: selectedMode == SoloMode.Sandbox);
        }
    }
}

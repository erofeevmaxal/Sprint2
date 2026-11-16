using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class ProgrammingMenu : MonoBehaviour
    {
        public NativeProgrammingEditor Editor;
        public ProgrammingSplitter Splitter;
        public Button CodeButton;
        public Button SplitButton;
        public Button SimulationButton;
        public Color SelectedColor;
        public Color IdleColor;
        public Color SelectedTextColor;
        public Color IdleTextColor;

        private MatchViewLayout viewLayout;
        private ProgrammingToolboxPanel toolbox;
        private int mode = 1;
        private float splitPosition = 0.6f;

        private void Start()
        {
            viewLayout = GetComponent<MatchViewLayout>();
            toolbox = Editor.GetComponent<ProgrammingToolboxPanel>();
            CodeButton.onClick.AddListener(ShowCode);
            SplitButton.onClick.AddListener(ShowSplit);
            SimulationButton.onClick.AddListener(ShowSimulation);
            Editor.Initialize();
            UpdateButtons();
            ApplyLayout();
            Canvas.ForceUpdateCanvases();
            Editor.Workspace.CodingArea.GetComponentInParent<ProgrammingWorkspaceZoom>().FrameAll();
        }

        private void Update() => ApplyLayout();

        private void ApplyLayout()
        {
            if (mode == 1) splitPosition = Splitter.Position;
            float width = mode == 1 && toolbox.IsOpen ? 1 : Splitter.Position;
            Splitter.Apply(width);
            viewLayout.Apply(width);
            Editor.gameObject.SetActive(width > 0);
            Splitter.gameObject.SetActive(mode == 1 && !toolbox.IsOpen);
        }

        public void ShowCode() => SetMode(0);
        public void ShowSplit() => SetMode(1);
        public void ShowSimulation() => SetMode(2);

        private void SetMode(int value)
        {
            if (mode == 1) splitPosition = Splitter.Position;
            mode = value;
            Splitter.Position = mode == 0 ? 1 : mode == 2 ? 0 : splitPosition;
            UpdateButtons();
            ApplyLayout();
        }

        private void UpdateButtons()
        {
            Button[] buttons = { CodeButton, SplitButton, SimulationButton };
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].image.color = i == mode ? SelectedColor : IdleColor;
                buttons[i].GetComponentInChildren<Text>().color = i == mode ? SelectedTextColor : IdleTextColor;
            }
        }
    }
}

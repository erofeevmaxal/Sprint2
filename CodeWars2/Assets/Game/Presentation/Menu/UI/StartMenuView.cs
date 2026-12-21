using Sprint2.Match;
using Sprint2.Training;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sprint2.Presentation.Menu
{
    public sealed partial class StartMenuView : MonoBehaviour
    {
        public GameObject MainPanel;
        public GameObject ConnectionPanel;
        public GameObject SoloModePanel;
        public Button StandardModeButton;
        public Button SoloBackButton;
        public Button SoloButton;
        public Button MultiplayerButton;
        public Button PlayButton;
        public Button TutorialButton;
        public Button HostButton;
        public Button JoinButton;
        public Button BackButton;
        public Text ConnectionStatus;
        public GameObject StatusDot;
        public Text BackLabel;
        public Color SelectedColor;
        public Color IdleColor;
        public Color SelectedBorderColor;
        public Color IdleBorderColor;
        public Image SoloBorder;
        public Image MultiplayerBorder;
        public string GameplayScene = "Main";

        private bool multiplayer;
        private bool waiting;

        private void Awake()
        {
            var click = GetComponent<AudioSource>();
            BindVolume(click);
            foreach (var button in GetComponentsInChildren<Button>(true))
                button.onClick.AddListener(click.Play);

            SoloButton.onClick.AddListener(SelectSolo);
            MultiplayerButton.onClick.AddListener(SelectMultiplayer);
            PlayButton.onClick.AddListener(Play);
            TutorialButton.onClick.AddListener(() => StartMatch(false, true));
            HostButton.onClick.AddListener(Host);
            JoinButton.onClick.AddListener(Join);
            BackButton.onClick.AddListener(Back);
            SandboxModeButton.onClick.AddListener(() => SelectMode(SoloMode.Sandbox));
            StandardModeButton.onClick.AddListener(() => SelectMode(SoloMode.Standard));
            SoloPlayButton.onClick.AddListener(StartSelectedMode);
            SoloBackButton.onClick.AddListener(ShowMain);

            ShowMain();
        }

        public void SelectSolo()
        {
            multiplayer = false;
            ApplySelection();
        }

        public void SelectMultiplayer()
        {
            multiplayer = true;
            ApplySelection();
        }

        private void ShowSoloModes()
        {
            SelectSolo();
            MainPanel.SetActive(false);
            SoloModePanel.SetActive(true);
            SelectMode(selectedMode);
        }

        public void Play()
        {
            if (!multiplayer)
            {
                ShowSoloModes();
                return;
            }

            ResetConnection();
            MainPanel.SetActive(false);
            ConnectionPanel.SetActive(true);
        }

        public void Host()
        {
            Connect(true);
        }

        public void Join()
        {
            if (entering) Connect(false);
            else BeginAddress();
        }

        public void Back()
        {
            if (waiting || entering)
            {
                ResetConnection();
                HostButton.Select();
                return;
            }

            ShowMain();
            PlayButton.Select();
        }

        private void ShowMain()
        {
            SoloModePanel.SetActive(false);
            MainPanel.SetActive(true);
            ConnectionPanel.SetActive(false);
            ResetConnection();
            ApplySelection();
        }

        private void StartMatch(bool accumulation, bool training = false, bool sandbox = false)
        {
            TrainingSession.Begin(training);
            SoloSession.Accumulation = accumulation;
            SoloSession.Sandbox = sandbox;
            SceneManager.LoadScene(GameplayScene);
        }

        private void ResetConnection()
        {
            EndAddress();
            Multiplayer.LanSession.Close();
            waiting = false;
            HostAddress.interactable = true;
            HostAddress.SetTextWithoutNotify(PlayerPrefs.GetString("LAN.IP", ""));
            HostButton.interactable = true;
            JoinButton.interactable = true;
            ConnectionStatus.text = string.Empty;
            StatusDot.SetActive(false);
            BackLabel.text = "Назад";
        }

        private void ApplySelection()
        {
            PlayButton.GetComponentInChildren<Text>().text = "Далее";
            SoloButton.image.color = multiplayer ? IdleColor : SelectedColor;
            MultiplayerButton.image.color = multiplayer ? SelectedColor : IdleColor;
            SoloBorder.color = multiplayer ? IdleBorderColor : SelectedBorderColor;
            MultiplayerBorder.color = multiplayer ? SelectedBorderColor : IdleBorderColor;
        }
    }
}

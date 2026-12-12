using Sprint2.Match;
using Sprint2.Presentation.Tutorial;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sprint2.Presentation.Menu
{
    public sealed class StartMenuView : MonoBehaviour
    {
        public GameObject MainPanel;
        public GameObject ConnectionPanel;
        public GameObject SoloModePanel;
        public Button StandardModeButton;
        public Button AccumulationModeButton;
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
            SoloButton.onClick.AddListener(SelectSolo);
            MultiplayerButton.onClick.AddListener(SelectMultiplayer);
            PlayButton.onClick.AddListener(Play);
            if (TutorialButton != null) TutorialButton.onClick.AddListener(StartTutorial);
            HostButton.onClick.AddListener(Host);
            JoinButton.onClick.AddListener(Join);
            BackButton.onClick.AddListener(Back);
            StandardModeButton.onClick.AddListener(() => StartSolo(false));
            AccumulationModeButton.onClick.AddListener(() => StartSolo(true));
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

        public void Play()
        {
            if (!multiplayer)
            {
                StartSolo(false);
                return;
            }

            ResetConnection();
            MainPanel.SetActive(false);
            ConnectionPanel.SetActive(true);
        }

        public void Host()
        {
            waiting = true;
            HostButton.interactable = false;
            JoinButton.interactable = false;
            ConnectionStatus.text = "Ожидается другой игрок";
            StatusDot.SetActive(true);
            BackLabel.text = "Отмена";
            BackButton.Select();
        }

        public void Join()
        {
            ConnectionStatus.text = "Подключение ещё не настроено";
            StatusDot.SetActive(false);
        }

        public void Back()
        {
            if (waiting)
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

        public void StartTutorial() => StartSolo(false, true);

        private void StartSolo(bool accumulation, bool tutorial = false)
        {
            SoloSession.Accumulation = accumulation;
            TutorialSession.OpenOnLoad = tutorial || (!accumulation && TutorialSession.IsFirstVisit);
            SceneManager.LoadScene(GameplayScene);
        }

        private void ResetConnection()
        {
            waiting = false;
            HostButton.interactable = true;
            JoinButton.interactable = true;
            ConnectionStatus.text = string.Empty;
            StatusDot.SetActive(false);
            BackLabel.text = "Назад";
        }

        private void ApplySelection()
        {
            SoloButton.image.color = multiplayer ? IdleColor : SelectedColor;
            MultiplayerButton.image.color = multiplayer ? SelectedColor : IdleColor;
            SoloBorder.color = multiplayer ? IdleBorderColor : SelectedBorderColor;
            MultiplayerBorder.color = multiplayer ? SelectedBorderColor : IdleBorderColor;
        }
    }
}

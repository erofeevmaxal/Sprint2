using Sprint2.Match;
using Sprint2.Presentation.Simulation;
using Sprint2.Programming;
using Unity.Entities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Presentation.Tutorial
{
    public sealed partial class TutorialController : MonoBehaviour
    {
        public ProgrammingMenu Menu;
        public NativeProgrammingEditor Editor;
        public RectTransform Content;
        public TutorialPanel Panel;
        public MatchControlsView MatchControls;
        public Button OpenButton;
        public TextAsset ShooterExample;
        public TextAsset RouteExample;
        public RectTransform Highlight;
        public RectTransform BaseHighlight;

        private const int Version = TutorialSession.Version;
        private const string PreferencePrefix = TutorialSession.PreferencePrefix;
        private World world;
        private EntityQuery matchQuery;
        private int page;
        private int round;
        private bool completed;
        private bool examples;
        private bool opened;
        private bool pendingOpen;
        private int openedFrame;
        private string feedback;

        public bool IsOpen => opened;

        private void Awake()
        {
            if (PlayerPrefs.GetInt(PreferencePrefix + "Version") == Version)
            {
                page = Mathf.Clamp(PlayerPrefs.GetInt(PreferencePrefix + "Page"), 0, TutorialPages.Steps.Length - 1);
                completed = PlayerPrefs.GetInt(PreferencePrefix + "Completed") != 0;
            }

            OpenButton.onClick.AddListener(Open);
            Panel.Close.onClick.AddListener(Close);
            Panel.Back.onClick.AddListener(Back);
            Panel.Next.onClick.AddListener(Next);
            Panel.Examples.onClick.AddListener(ToggleExamples);
            Panel.Practice.onClick.AddListener(TogglePractice);
            Panel.Restart.onClick.AddListener(Restart);
            Panel.Shooter.onClick.AddListener(() => AddExample("Стрелок", ShooterExample));
            Panel.Route.onClick.AddListener(() => AddExample("Короткий обход", RouteExample));
            Panel.gameObject.SetActive(false);
            if (Highlight != null) Highlight.gameObject.SetActive(false);
            if (BaseHighlight != null) BaseHighlight.gameObject.SetActive(false);
            MatchControls.ConfigureTutorialInput(Panel.Rect, (RectTransform)OpenButton.transform);
        }

        private void Update()
        {
            bool ready = TryGetMatch(out var state) && Editor.IsInitialized;
            UpdatePractice();
            OpenButton.interactable = ready;
            if (ready && (pendingOpen || TutorialSession.OpenOnLoad))
            {
                TutorialSession.OpenOnLoad = false;
                pendingOpen = false;
                Open();
            }
            if (!opened) return;
            if (Time.frameCount > openedFrame && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            Panel.SetCanAdd(ready && !state.Finished);
            if (ready && round != state.RoundNumber)
            {
                if (round != 0) feedback = "Начался новый раунд. Размести робота и назначь ему программу ещё раз.";
                round = state.RoundNumber;
            }
            Panel.Status.text = !ready ? "Симуляция загружается…"
                : state.Finished ? "Итоги раунда. Программы сохранятся; вскоре начнётся следующий раунд."
                : feedback ?? (practice ? practiceState.Hint : "Раунд идёт. Шаги переключаются вручную.");
            if (practice) Panel.Next.interactable = ready && state.Running && !state.Finished;
        }

        private void LateUpdate()
        {
            if (!opened) return;
            ApplyLayout();
            UpdateHighlight();
        }

        public void Open()
        {
            if (!Editor.IsInitialized || !TryGetMatch(out var state))
            {
                pendingOpen = true;
                return;
            }
            if (opened) return;

            GetComponent<Sprint2.Programming.Help.BlockHelpController>()?.CloseForTutorial();
            opened = true;
            openedFrame = Time.frameCount;
            round = state.RoundNumber;
            originalMinimum = Content.offsetMin;
            originalMaximum = Content.offsetMax;
            warning = (RectTransform)MatchControls.WarningPanel.transform;
            originalWarningMinimum = warning.offsetMin;
            originalWarningMaximum = warning.offsetMax;
            Panel.gameObject.SetActive(true);
            MatchControls.CancelDeploymentDrag();
            RefreshPage();
            ApplyLayout();
        }

        public void Close()
        {
            pendingOpen = false;
            if (!opened) return;

            opened = false;
            Content.offsetMin = originalMinimum;
            Content.offsetMax = originalMaximum;
            if (warning != null)
            {
                warning.offsetMin = originalWarningMinimum;
                warning.offsetMax = originalWarningMaximum;
            }
            Panel.gameObject.SetActive(false);
            if (Highlight != null) Highlight.gameObject.SetActive(false);
            if (BaseHighlight != null) BaseHighlight.gameObject.SetActive(false);
            MatchControls.CancelDeploymentDrag();
            SaveProgress();
        }

        private void Next()
        {
            if (practice) { RetryPractice(); return; }
            if (page == TutorialPages.Steps.Length - 1)
            {
                completed = true;
                Close();
                return;
            }
            page++;
            RefreshPage();
        }

        private void Back()
        {
            if (practice) practice = false;
            else if (examples) examples = false;
            else page = Mathf.Max(0, page - 1);
            RefreshPage();
        }

        private void ToggleExamples()
        {
            practice = false;
            examples = !examples;
            RefreshPage();
        }

        private void Restart()
        {
            page = 0;
            practice = false;
            practiceState.Reset();
            examples = completed = false;
            RefreshPage();
        }

        private void RefreshPage()
        {
            feedback = null;
            if (practice) Panel.ShowPractice(practiceState);
            else Panel.ShowPage(page, examples, completed);
            SaveProgress();
        }

        private void AddExample(string title, TextAsset source)
        {
            if (!TryGetMatch(out var state) || state.Finished)
            {
                feedback = "Дождись начала следующего раунда.";
                return;
            }
            Menu.ShowSplit();
            if (Editor.TryAppendExample(title, source.text, out int slot, out string error))
            {
                feedback = $"Добавлена вкладка «{Editor.ProgramName(slot)}». Перетащи её название на своего робота.";
                if (practice)
                {
                    practiceTab = Editor.UnitButtons[slot];
                    practiceState.Begin(source == ShooterExample ? TutorialExercise.Shooter : TutorialExercise.Route,
                        slot, Editor.ProgramName(slot), practiceReader.Read());
                    feedback = null;
                    Panel.ShowPractice(practiceState);
                }
            }
            else feedback = error;
        }

        private bool TryGetMatch(out MatchState state)
        {
            state = default;
            var current = World.DefaultGameObjectInjectionWorld;
            if (current != world)
            {
                Disconnect();
                if (current == null || !current.IsCreated) return false;
                world = current;
                matchQuery = world.EntityManager.CreateEntityQuery(typeof(MatchState));
            }
            return world != null && world.IsCreated && matchQuery.TryGetSingleton(out state);
        }

        private void SaveProgress()
        {
            PlayerPrefs.SetInt(PreferencePrefix + "Version", Version);
            PlayerPrefs.SetInt(PreferencePrefix + "Page", page);
            PlayerPrefs.SetInt(PreferencePrefix + "Completed", completed ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void OnDisable() => Close();
        private void OnDestroy()
        {
            practiceReader.Dispose();
            Disconnect();
        }

        private void Disconnect()
        {
            if (world != null && world.IsCreated) matchQuery.Dispose();
            world = null;
        }
    }
}

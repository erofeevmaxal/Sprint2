using Sprint2.Lobby;
using Sprint2.Match;
using Sprint2.UI;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class ProgrammingMenu : MonoBehaviour
    {
        public NativeProgrammingEditor Editor;
        public GameObject LobbyPanel;
        public GameObject LobbyBackground;
        public GameObject Hud;
        public Text Status;
        public Button ActionButton;
        public Text ActionCaption;
        public Button LeaveButton;
        public ProgrammingSplitter Splitter;

        private ConnectionMenu connection;
        private MatchState match;
        private bool loaded;
        private bool initialized;
        private int slot;
        private MatchViewLayout viewLayout;
        private MatchState displayedMatch;
        private int displayedSlot = -1;
        private bool displayedLoaded;

        private void Start()
        {
            connection = FindFirstObjectByType<ConnectionMenu>();
            viewLayout = GetComponent<MatchViewLayout>();
            ActionButton.onClick.AddListener(Act);
            LeaveButton.onClick.AddListener(() => connection.Leave());
            Hud.SetActive(false);
            Editor.gameObject.SetActive(false);
            Editor.Submitted += SubmitPrograms;
        }

        private void Update()
        {
            if (!LobbyClient.TryRead(connection.Session, out var lobby, out int id)) return;
            bool playing = lobby.Phase != MatchPhase.Lobby;
            LobbyPanel.SetActive(!playing);
            LobbyBackground.SetActive(!playing);
            if (!playing)
            {
                Hud.SetActive(false);
                Splitter.gameObject.SetActive(false);
                Editor.gameObject.SetActive(false);
                return;
            }

            using var query = connection.Session.Client.EntityManager.CreateEntityQuery(typeof(MatchState));
            if (query.IsEmptyIgnoreFilter) return;
            match = query.GetSingleton<MatchState>();
            slot = id == lobby.FirstPlayerId ? 0 : 1;
            bool programming = match.Phase == MatchPhase.Programming;
            Splitter.Apply(programming);
            bool showEditor = programming && Splitter.Position > 0;
            viewLayout.Apply(programming ? Splitter.Position : 0);
            Editor.gameObject.SetActive(showEditor);
            if (showEditor && !initialized)
            {
                initialized = true;
                Editor.Initialize(slot);
                loaded = true;
            }

            if (displayedSlot == slot && displayedLoaded == loaded && displayedMatch.Phase == match.Phase &&
                displayedMatch.Round == match.Round && displayedMatch.ReadyMask == match.ReadyMask &&
                displayedMatch.RemainingSeconds == match.RemainingSeconds &&
                displayedMatch.FirstScore == match.FirstScore && displayedMatch.SecondScore == match.SecondScore &&
                displayedMatch.RoundWinner == match.RoundWinner) return;
            displayedSlot = slot;
            displayedLoaded = loaded;
            displayedMatch = match;

            bool ready = (match.ReadyMask & (1 << slot)) != 0;
            bool finished = match.Phase == MatchPhase.Finished;
            string phase = finished ? "Матч завершён" : programming ? "Программирование" :
                match.Phase == MatchPhase.Simulation ? "Симуляция" : "Раунд завершён";
            Status.text = $"{phase}\n\nРаунд {match.Round}/5\n{match.RemainingSeconds / 60:00}:{match.RemainingSeconds % 60:00}\n\n" +
                (slot == 0 ? "Ваши кубики — синие" : "Ваши кубики — оранжевые") +
                $"\n\n{MatchResultText.Score(match)}" +
                (programming ? $"\n\nГотовы: {(match.ReadyMask & 1) + ((match.ReadyMask >> 1) & 1)}/2" :
                    match.Phase == MatchPhase.RoundResult || finished ?
                        $"\n{MatchResultText.Result(finished ? match.Winner : match.RoundWinner, slot)}" : "");
            ActionCaption.text = finished ? "В главное меню" : programming ? (ready ? "Отменить готовность" : "Готов") :
                match.Phase == MatchPhase.Simulation ? "Сдаться" : ready ? "Ожидание…" : "Продолжить";
            ActionButton.interactable = finished || (programming ? loaded : !ready);
        }

        private void Act()
        {
            if (match.Phase == MatchPhase.Finished)
            {
                connection.Leave();
                return;
            }
            bool ready = (match.ReadyMask & (1 << slot)) != 0;
            if (match.Phase == MatchPhase.Programming && !ready)
            {
                Editor.Submit(true);
                return;
            }
            LobbyClient.Send(connection.Session, new RoundActionRequest
            {
                Round = match.Round, Phase = match.Phase, Ready = !ready,
                Action = match.Phase == MatchPhase.Programming ? RoundAction.Ready :
                    match.Phase == MatchPhase.Simulation ? RoundAction.Surrender : RoundAction.Continue
            });
        }

        private void SubmitPrograms(string code, bool ready)
        {
            if (match.Phase != MatchPhase.Programming) return;
            LobbyClient.Send(connection.Session, new SubmitProgramsRequest
            {
                Round = match.Round,
                Ready = ready,
                Programs = new FixedString4096Bytes(code)
            });
        }

        private void OnDestroy()
        {
            if (Editor != null) Editor.Submitted -= SubmitPrograms;
        }
    }
}

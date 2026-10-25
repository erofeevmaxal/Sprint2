using Sprint2.Lobby;
using Sprint2.Match;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.UI
{
    public sealed class LobbyMenu : MonoBehaviour
    {
        public Text Title;
        public Text Players;
        public Text Description;
        public Text ReadyCaption;
        public Button ModeButton;
        public Button ReadyButton;
        public Button StartButton;
        public Button LeaveButton;

        private ConnectionMenu connection;

        private void Start()
        {
            connection = FindFirstObjectByType<ConnectionMenu>();
            ReadyButton.onClick.AddListener(ToggleReady);
            ModeButton.onClick.AddListener(() => LobbyClient.Send(connection.Session,
                new SelectGameModeRequest { Mode = GameMode.CaptureTheFlag }));
            StartButton.onClick.AddListener(() => LobbyClient.Send(connection.Session, new StartMatchRequest()));
            LeaveButton.onClick.AddListener(() => connection.Leave());
        }

        private void Update()
        {
            if (connection == null || !LobbyClient.TryRead(connection.Session, out var lobby, out int id))
            {
                Players.text = "Ожидание состояния сервера…";
                ReadyButton.interactable = false;
                StartButton.interactable = false;
                return;
            }

            bool inLobby = lobby.Phase == MatchPhase.Lobby;
            bool host = lobby.HostId == id;
            if (!inLobby)
            {
                ShowMatch(lobby, id);
                return;
            }
            Title.text = "Лобби";
            Players.text = PlayerLine(lobby.FirstPlayerId, lobby) + "\n\n" + PlayerLine(lobby.SecondPlayerId, lobby);
            ModeButton.interactable = host && inLobby;
            ReadyButton.gameObject.SetActive(inLobby);
            ReadyButton.interactable = true;
            ReadyCaption.text = lobby.IsReady(id) ? "Отменить готовность" : "Готов";
            StartButton.gameObject.SetActive(host && inLobby);
            StartButton.interactable = lobby.CanStart;
            Description.text = !inLobby
                ? "Матч запущен • программирование\nРедактор программ будет подключён на следующем этапе."
                : lobby.CanStart
                    ? "Оба игрока готовы. Хост может начать матч."
                    : "2 игрока • по 3 кубика • 5 раундов\nДля запуска оба игрока должны нажать «Готов».";
        }

        private void ToggleReady()
        {
            if (LobbyClient.TryRead(connection.Session, out var lobby, out int id))
            {
                if (lobby.Phase == MatchPhase.Lobby)
                    LobbyClient.Send(connection.Session, new SetLobbyReadyRequest { Ready = !lobby.IsReady(id) });
                else
                {
                    using var query = connection.Session.Client.EntityManager.CreateEntityQuery(typeof(MatchState));
                    if (query.IsEmptyIgnoreFilter) return;
                    var match = query.GetSingleton<MatchState>();
                    int bit = id == lobby.FirstPlayerId ? 1 : 2;
                    LobbyClient.Send(connection.Session, new RoundActionRequest
                    {
                        Round = match.Round, Phase = match.Phase,
                        Action = match.Phase == MatchPhase.Programming ? RoundAction.Ready :
                            match.Phase == MatchPhase.Simulation ? RoundAction.Surrender : RoundAction.Continue,
                        Ready = (match.ReadyMask & bit) == 0
                    });
                }
            }
        }

        private void ShowMatch(LobbyState lobby, int id)
        {
            using var query = connection.Session.Client.EntityManager.CreateEntityQuery(typeof(MatchState));
            if (query.IsEmptyIgnoreFilter) return;
            var match = query.GetSingleton<MatchState>();
            if (match.Round == 0) return;
            int bit = id == lobby.FirstPlayerId ? 1 : 2;
            bool ready = (match.ReadyMask & bit) != 0;
            ModeButton.interactable = false;
            StartButton.gameObject.SetActive(false);
            ReadyButton.gameObject.SetActive(match.Phase != MatchPhase.Finished);
            ReadyButton.interactable = match.Phase != MatchPhase.RoundResult || !ready;
            Players.text = $"Раунд {match.Round} / {MatchState.RoundCount}";
            switch (match.Phase)
            {
                case MatchPhase.Programming:
                    Title.text = "Программирование";
                    ReadyCaption.text = ready ? "Отменить готовность" : "Готов";
                    Description.text = $"Осталось {match.RemainingSeconds / 60:00}:{match.RemainingSeconds % 60:00} • Готовы: {CountReady(match.ReadyMask)}/2\nBlockly пока не подключён — проверка цикла раундов.";
                    break;
                case MatchPhase.Simulation:
                    Title.text = "Симуляция";
                    ReadyCaption.text = "Сдаться";
                    Description.text = $"Осталось {match.RemainingSeconds / 60:00}:{match.RemainingSeconds % 60:00}\nИсполнение программ будет добавлено следующим этапом.";
                    break;
                case MatchPhase.RoundResult:
                    Title.text = "Результат раунда";
                    ReadyCaption.text = ready ? "Ожидание второго игрока" : "Продолжить";
                    Description.text = (match.FlagCaptured ? "Флаг был захвачен." : "Раунд завершён.") +
                        $"\nПродолжить: {CountReady(match.ReadyMask)}/2";
                    break;
                case MatchPhase.Finished:
                    Title.text = "Матч завершён";
                    Description.text = MatchResultText.Score(match) + "\n" + MatchResultText.Result(match.Winner, bit == 1 ? 0 : 1);
                    break;
            }
        }

        private static int CountReady(byte mask) => (mask & 1) + ((mask >> 1) & 1);

        private static string PlayerLine(int id, LobbyState lobby)
        {
            if (id == 0) return "Ожидание второго игрока…";
            string role = id == lobby.HostId ? "Хост" : "Игрок";
            return $"{role} {id}     •     {(lobby.IsReady(id) ? "Готов" : "Не готов")}";
        }
    }
}

using Sprint2.Lobby;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.UI
{
    public sealed class LobbyMenu : MonoBehaviour
    {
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
                LobbyClient.Send(connection.Session, new SetLobbyReadyRequest { Ready = !lobby.IsReady(id) });
        }

        private static string PlayerLine(int id, LobbyState lobby)
        {
            if (id == 0) return "Ожидание второго игрока…";
            string role = id == lobby.HostId ? "Хост" : "Игрок";
            return $"{role} {id}     •     {(lobby.IsReady(id) ? "Готов" : "Не готов")}";
        }
    }
}

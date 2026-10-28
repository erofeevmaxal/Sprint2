using System;
using System.Collections;
using Sprint2.Lobby;
using Sprint2.Networking;
using Sprint2.Practice;
using Unity.NetCode;
using Unity.Scenes;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sprint2.UI
{
    public sealed class ConnectionMenu : MonoBehaviour
    {
        public const string LobbyScenePath = "Assets/Game/Scenes/Lobby.unity";
        public SubScene GameData;
        public GameObject MenuPanel;
        public Button HostButton;
        public Button ClientButton;
        public Button LeaveButton;
        public Text StatusLabel;
        public LocalSession Session { get; private set; }

        private float startedAt;
        private bool wasConnected;
        private bool openingLobby;
        private Canvas canvas;

        private void Start()
        {
            canvas = GetComponent<Canvas>();
            Application.runInBackground = true;
            HostButton.onClick.AddListener(() => Connect(true));
            ClientButton.onClick.AddListener(() => Connect(false));
            LeaveButton.onClick.AddListener(Leave);
            LeaveButton.gameObject.SetActive(false);
            StatusLabel.text = "Локальная игра • 127.0.0.1:7979";

            string[] args = Environment.GetCommandLineArgs();
            int role = Array.IndexOf(args, "-role");
            if (role >= 0 && role + 1 < args.Length)
                Connect(args[role + 1].Equals("host", StringComparison.OrdinalIgnoreCase));
            else if (EditorPracticeMode.IsDefault)
                Connect(true, true);
        }

        public void Connect(bool host) => Connect(host, false);

        private void Connect(bool host, bool practice)
        {
            if (Session != null || openingLobby || SceneManager.GetSceneByPath(LobbyScenePath).isLoaded) return;
            Session = new LocalSession();
            if (!Session.Start(host, GameData.SceneGUID, practice))
            {
                Session = null;
                StatusLabel.text = "Порт занят. Выбери «Клиент», если хост уже запущен.";
                return;
            }

            startedAt = Time.realtimeSinceStartup;
            wasConnected = false;
            MenuPanel.SetActive(false);
            LeaveButton.gameObject.SetActive(true);
            StatusLabel.text = "Загрузка поля и лобби…";
            StartCoroutine(OpenLobby());
        }

        private void Update()
        {
            if (Session?.Client == null || !Session.Client.IsCreated) return;
            if (openingLobby) return;
            if (!Session.NetworkStarted)
            {
                startedAt = Time.realtimeSinceStartup;
                if (!Session.TryConnect()) return;
            }
            Session.BindHost();
            using var connections = Session.Client.EntityManager.CreateEntityQuery(typeof(NetworkId));
            if (connections.IsEmptyIgnoreFilter)
            {
                if (wasConnected || Time.realtimeSinceStartup - startedAt > 15f)
                {
                    Leave();
                    StatusLabel.text = "Соединение завершено. Проверь, что хост запущен и лобби свободно.";
                }
                return;
            }

            wasConnected = true;
        }

        private IEnumerator OpenLobby()
        {
            openingLobby = true;
            yield return SceneManager.LoadSceneAsync(LobbyScenePath, LoadSceneMode.Additive);
            if (Session == null)
                yield return SceneManager.UnloadSceneAsync(LobbyScenePath);
            else
                canvas.enabled = false;
            openingLobby = false;
        }

        public void Leave()
        {
            Session?.Dispose();
            Session = null;
            if (!openingLobby && SceneManager.GetSceneByPath(LobbyScenePath).isLoaded)
                SceneManager.UnloadSceneAsync(LobbyScenePath);
            canvas.enabled = true;
            MenuPanel.SetActive(true);
            LeaveButton.gameObject.SetActive(false);
            StatusLabel.text = "Локальная игра • 127.0.0.1:7979";
        }

        private void OnDestroy() => Session?.Dispose();
    }
}

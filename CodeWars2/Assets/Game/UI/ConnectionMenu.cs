using System;
using Sprint2.Networking;
using Sprint2.Players;
using Unity.Collections;
using Unity.NetCode;
using Unity.Scenes;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.UI
{
    public sealed class ConnectionMenu : MonoBehaviour
    {
        public SubScene GameData;
        public GameObject MenuPanel;
        public Button HostButton;
        public Button ClientButton;
        public Button LeaveButton;
        public Text StatusLabel;

        private LocalSession session;
        private float startedAt;
        private bool wasConnected;
        private bool isHost;
        private int lastPlayerCount = -1;

        private void Start()
        {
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
        }

        public void Connect(bool host)
        {
            if (session != null) return;
            session = new LocalSession();
            if (!session.Start(host, GameData.SceneGUID))
            {
                session = null;
                StatusLabel.text = "Порт занят. Выбери «Клиент», если хост уже запущен.";
                return;
            }

            isHost = host;
            startedAt = Time.realtimeSinceStartup;
            wasConnected = false;
            lastPlayerCount = -1;
            MenuPanel.SetActive(false);
            LeaveButton.gameObject.SetActive(true);
            StatusLabel.text = "Подключение к локальному хосту…";
        }

        private void Update()
        {
            if (session?.Client == null || !session.Client.IsCreated) return;

            var manager = session.Client.EntityManager;
            using var connections = manager.CreateEntityQuery(typeof(NetworkId));
            if (connections.IsEmptyIgnoreFilter)
            {
                if (wasConnected || Time.realtimeSinceStartup - startedAt > 15f)
                {
                    Leave();
                    StatusLabel.text = "Нет соединения. Запусти хост и подключись снова.";
                }
                return;
            }

            wasConnected = true;
            int id = connections.GetSingleton<NetworkId>().Value;
            using var players = manager.CreateEntityQuery(typeof(SquarePatrol), typeof(GhostOwner));
            using var owners = players.ToComponentDataArray<GhostOwner>(Allocator.Temp);
            using var routes = players.ToComponentDataArray<SquarePatrol>(Allocator.Temp);
            int slot = -1;
            for (int i = 0; i < owners.Length; i++)
                if (owners[i].NetworkId == id) slot = routes[i].Slot;

            string role = isHost ? "Хост" : "Клиент";
            StatusLabel.text = slot < 0 ? $"{role} • загрузка поля…" :
                $"{role} • игрок {id} • участок {slot + 1} • игроков: {owners.Length}";

            if (slot >= 0 && lastPlayerCount != owners.Length)
            {
                lastPlayerCount = owners.Length;
                Debug.Log($"Client {id}: replicated players={owners.Length}, own slot={slot + 1}.");
            }
        }

        public void Leave()
        {
            session?.Dispose();
            session = null;
            MenuPanel.SetActive(true);
            LeaveButton.gameObject.SetActive(false);
            StatusLabel.text = "Локальная игра • 127.0.0.1:7979";
        }

        private void OnDestroy()
        {
            session?.Dispose();
        }
    }
}

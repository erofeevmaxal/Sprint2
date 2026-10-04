using System;
using System.IO;
using Gree.UnityWebView;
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
        public WebViewObject WebView;
        public GameObject LobbyPanel;
        public GameObject LobbyBackground;
        public GameObject Hud;
        public Text Status;
        public Button ActionButton;
        public Text ActionCaption;
        public Button LeaveButton;
        public Button EditorButton;
        public Text EditorCaption;

        private ConnectionMenu connection;
        private MatchState match;
        private bool loaded;
        private bool initialized;
        private bool visible;
        private int slot;
        private bool editorOpen = true;
        private MatchViewLayout viewLayout;

        [Serializable]
        private sealed class Message
        {
            public string type;
            public string name;
            public string json;
            public string code;
            public bool ready;
        }

        [Serializable]
        private sealed class FileList { public string[] names; }

        private void Start()
        {
            connection = FindFirstObjectByType<ConnectionMenu>();
            viewLayout = GetComponent<MatchViewLayout>();
            ActionButton.onClick.AddListener(Act);
            EditorButton.onClick.AddListener(() => editorOpen = !editorOpen);
            LeaveButton.onClick.AddListener(() => connection.Leave());
            Hud.SetActive(false);
        }

        private void Update()
        {
            if (!LobbyClient.TryRead(connection.Session, out var lobby, out int id)) return;
            bool playing = lobby.Phase != MatchPhase.Lobby;
            LobbyPanel.SetActive(!playing);
            LobbyBackground.SetActive(!playing);
            Hud.SetActive(playing);
            if (!playing) return;

            using var query = connection.Session.Client.EntityManager.CreateEntityQuery(typeof(MatchState));
            if (query.IsEmptyIgnoreFilter) return;
            match = query.GetSingleton<MatchState>();
            if (match.Phase == MatchPhase.Finished)
            {
                connection.Leave();
                return;
            }
            slot = id == lobby.FirstPlayerId ? 0 : 1;
            bool programming = match.Phase == MatchPhase.Programming;
            bool showEditor = programming && editorOpen;
            viewLayout.Apply(showEditor);
            EditorButton.gameObject.SetActive(programming);
            EditorCaption.text = editorOpen ? "Скрыть редактор" : "Открыть редактор";
            if (programming && !initialized)
            {
                initialized = true;
                WebView.Init(cb: Receive, err: error => Status.text = "Blockly: " + error);
                WebView.LoadURL(new Uri(Path.Combine(Application.streamingAssetsPath, "Blockly", "editor.html")).AbsoluteUri);
            }
            if (initialized)
            {
                WebView.SetMargins(0, 0, Mathf.RoundToInt(Screen.width * (1 - MatchViewLayout.EditorWidth)), 0);
                if (visible != showEditor)
                {
                    visible = showEditor;
                    WebView.SetVisibility(visible);
                }
            }

            bool ready = (match.ReadyMask & (1 << slot)) != 0;
            string phase = programming ? "Программирование" : match.Phase == MatchPhase.Simulation ? "Симуляция" : "Раунд завершён";
            Status.text = $"{phase}\n\nРаунд {match.Round}/5\n{match.RemainingSeconds / 60:00}:{match.RemainingSeconds % 60:00}\n\n" +
                (slot == 0 ? "Ваши кубики — синие" : "Ваши кубики — оранжевые") +
                (programming ? $"\n\nГотовы: {(match.ReadyMask & 1) + ((match.ReadyMask >> 1) & 1)}/2" : "");
            ActionCaption.text = programming ? (ready ? "Отменить готовность" : "Готов / запуск") :
                match.Phase == MatchPhase.Simulation ? "Сдаться" : ready ? "Ожидание…" : "Продолжить";
            ActionButton.interactable = programming ? loaded : match.Phase != MatchPhase.Finished && !ready;
        }

        private void Act()
        {
            bool ready = (match.ReadyMask & (1 << slot)) != 0;
            if (match.Phase == MatchPhase.Programming && !ready)
            {
                WebView.EvaluateJS("window.gameEditor.submit(true);");
                return;
            }
            LobbyClient.Send(connection.Session, new RoundActionRequest
            {
                Round = match.Round, Phase = match.Phase, Ready = !ready,
                Action = match.Phase == MatchPhase.Programming ? RoundAction.Ready :
                    match.Phase == MatchPhase.Simulation ? RoundAction.Surrender : RoundAction.Continue
            });
        }

        private void Receive(string json)
        {
            var message = JsonUtility.FromJson<Message>(json);
            try
            {
                switch (message.type)
                {
                    case "ready":
                        loaded = true;
                        WebView.EvaluateJS("window.gameEditor.restore(" + ProgramStorage.Load("Автосохранение-" + slot) + ");");
                        RefreshFiles();
                        break;
                    case "programs":
                        if (match.Phase != MatchPhase.Programming) return;
                        ProgramStorage.Save("Автосохранение-" + slot, message.json);
                        if (message.code != null && message.code.Length <= 770)
                            LobbyClient.Send(connection.Session, new SubmitProgramsRequest
                            {
                                Round = match.Round, Ready = message.ready,
                                Programs = new FixedString4096Bytes(message.code)
                            });
                        break;
                    case "save":
                        ProgramStorage.Save(message.name, message.json);
                        RefreshFiles();
                        break;
                    case "load":
                        WebView.EvaluateJS("window.gameEditor.restore(" + ProgramStorage.Load(message.name) + ");");
                        break;
                }
            }
            catch (IOException error) { Debug.LogWarning(error.Message); }
        }

        private void RefreshFiles() => WebView.EvaluateJS("window.gameEditor.files(" +
            JsonUtility.ToJson(new FileList { names = ProgramStorage.Names() }) + ");");

        private void OnDestroy()
        {
            if (initialized) WebView.SetVisibility(false);
        }
    }
}

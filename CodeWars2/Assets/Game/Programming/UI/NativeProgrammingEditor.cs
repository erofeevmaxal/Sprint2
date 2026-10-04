using System;
using System.IO;
using UBlockly.UGUI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed class NativeProgrammingEditor : MonoBehaviour
    {
        public WorkspaceView Workspace;
        public Button[] UnitButtons;
        public Button NewButton;
        public Button ExampleButton;
        public Button SaveButton;
        public Button LoadButton;
        public InputField SaveName;
        public Dropdown Files;
        public Text Feedback;
        public event Action<string, bool> Submitted;

        private BlockProgramSave data = new BlockProgramSave();
        private int selected;
        private int slot;
        private bool initialized;
        private float nextCheck = float.PositiveInfinity;
        private string lastSnapshot;

        public void Initialize(int playerSlot)
        {
            slot = playerSlot;
            for (int i = 0; i < UnitButtons.Length; i++)
            {
                int index = i;
                UnitButtons[i].onClick.AddListener(() => Select(index));
            }
            NewButton.onClick.AddListener(() => Replace(BlockProgramSave.Empty));
            ExampleButton.onClick.AddListener(() => Replace(ProgramExamples.PushEnemy));
            SaveButton.onClick.AddListener(Save);
            LoadButton.onClick.AddListener(Load);
            try { data = BlockProgramSave.Read(ProgramStorage.Load("Автосохранение-" + slot)); }
            catch (Exception error) when (error is IOException || error is Newtonsoft.Json.JsonException)
            { Feedback.text = error.Message; }
            Show();
            RefreshFiles();
            initialized = true;
            Submit(false);
        }

        private void Update()
        {
            if (!initialized) return;
            if ((Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame) ||
                (Keyboard.current != null && Keyboard.current.anyKey.wasReleasedThisFrame))
                nextCheck = Time.unscaledTime + 0.15f;
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = float.PositiveInfinity;
            string snapshot = Snapshot();
            if (snapshot != lastSnapshot) Submit(false);
        }

        private string Snapshot() => UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(Workspace.Workspace));

        private void OnDisable()
        {
            if (!initialized || Workspace == null || Workspace.Workspace == null) return;
            if (Snapshot() != lastSnapshot) Submit(false);
            foreach (var dialog in GetComponentInParent<Canvas>().GetComponentsInChildren<BaseDialog>())
                Destroy(dialog.gameObject);
        }

        private void Remember()
        {
            lastSnapshot = Snapshot();
            data.programs[selected] = lastSnapshot;
        }

        private void Select(int index)
        {
            Remember();
            selected = index;
            Show();
        }

        private void Replace(string xml)
        {
            data.programs[selected] = xml;
            Show();
            Submit(false);
        }

        private void Show()
        {
            Workspace.CleanViews();
            UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(data.programs[selected]), Workspace.Workspace);
            Workspace.BuildViews();
            for (int i = 0; i < UnitButtons.Length; i++) UnitButtons[i].interactable = i != selected;
            Remember();
        }

        public void Submit(bool ready)
        {
            Remember();
            try
            {
                ProgramStorage.Save("Автосохранение-" + slot, JsonUtility.ToJson(data));
                var codes = new string[3];
                for (int i = 0; i < 3; i++) codes[i] = BlockProgramCompiler.Compile(data.programs[i]);
                Submitted?.Invoke(string.Join("|", codes), ready);
                ProgramCodec.TryDecode(codes[selected], out var instructions);
                Feedback.text = ready ? "Программы отправлены. Ожидаем игроков." :
                    $"Кубик {selected + 1}: {instructions.Length} / {ProgramCodec.MaxInstructions} инструкций";
            }
            catch (InvalidOperationException error)
            {
                Submitted?.Invoke("||", false);
                Feedback.text = error.Message;
            }
            catch (IOException error) { Feedback.text = error.Message; }
        }

        private void Save()
        {
            Remember();
            try
            {
                ProgramStorage.Save(SaveName.text, JsonUtility.ToJson(data));
                RefreshFiles();
                Feedback.text = "Набор трёх программ сохранён.";
            }
            catch (IOException error) { Feedback.text = error.Message; }
        }

        private void Load()
        {
            if (Files.options.Count == 0) return;
            try
            {
                data = BlockProgramSave.Read(ProgramStorage.Load(Files.options[Files.value].text));
                Show();
                Submit(false);
            }
            catch (Exception error) when (error is IOException || error is Newtonsoft.Json.JsonException || error is InvalidOperationException)
            { Feedback.text = error.Message; }
        }

        private void RefreshFiles()
        {
            Files.ClearOptions();
            Files.AddOptions(new System.Collections.Generic.List<string>(ProgramStorage.Names()));
        }
    }
}

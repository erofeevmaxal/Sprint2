using System;
using System.Collections.Generic;
using System.IO;
using Sprint2.Match;
using Sprint2.Programming.Model;
using UBlockly.UGUI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    public sealed partial class NativeProgrammingEditor : MonoBehaviour
    {
        public WorkspaceView Workspace;
        public CanvasGroup BlockInput;
        public Button[] UnitButtons;
        public Button UnitButtonPrefab;
        public Button NewButton;
        public Button SaveButton;
        public Button LoadButton;
        public InputField SaveName;
        public Dropdown Files;
        public Text Feedback;
        public Color SelectedTabColor;
        public Color IdleTabColor;

        private static string AutosaveName => SoloSession.Accumulation ? "Автосохранение-Накопление" : "Автосохранение-0";

        private readonly ExecutingBlockHighlight executingBlockHighlight = new ExecutingBlockHighlight();
        private readonly ProgramBlockFeedback blockFeedback = new ProgramBlockFeedback();
        private readonly ProgramValidation validation = new ProgramValidation();
        private readonly MapSelectionReferences mapSelections = new MapSelectionReferences();
        private BlockProgramSave data = new BlockProgramSave();
        private int selected;
        private bool initialized;
        private float nextCheck = float.PositiveInfinity;
        private string lastSnapshot;
        private string lastSavedJson;
        private Canvas canvas;
        private readonly ProgramBlockDefaults blockDefaults = new();
        private readonly ProgramEditHistory history = new();

        public bool IsInitialized => initialized;
        internal int SelectedProgramSlot => selected;
        internal bool CanEditBlocks => initialized && isActiveAndEnabled && !HelpInputBlocked && BlockInput.interactable;
        internal bool CanSelectBlocks => initialized && isActiveAndEnabled && !HelpInputBlocked && BlockInput.blocksRaycasts;
        internal IReadOnlyCollection<MapReference> MapSelections => SoloSession.Accumulation && !accumulation
            ? Array.Empty<MapReference>() : mapSelections.Read(data.programs, UnitButtons.Length);

        internal void ShowExecutingBlock(string blockId)
        {
            if (isActiveAndEnabled) executingBlockHighlight.Show(Workspace, blockId);
        }

        internal ProgramValidation ValidatePrograms()
        {
            if (selected >= 0) data.programs[selected] = Snapshot();
            validation.Update(data.programs, UnitButtons.Length);
            if (selected >= 0) blockFeedback.Show(Workspace, validation.Types[selected], validation.Errors[selected]);
            return validation;
        }

        public void Initialize()
        {
            canvas = GetComponentInParent<Canvas>();
            ProgramTabs = (RectTransform)UnitButtons[0].transform.parent;

            for (int i = 0; i < UnitButtons.Length; i++)
                BindProgramButton(UnitButtons[i]);

            NewButton.onClick.AddListener(() => Replace(BlockProgramSave.Empty));
            SaveButton.onClick.AddListener(Save);
            LoadButton.onClick.AddListener(Load);

            try { data = BlockProgramSave.Read(ProgramStorage.Load(AutosaveName)); }
            catch (Exception error) when (error is IOException || error is Newtonsoft.Json.JsonException || error is InvalidOperationException)
            { Feedback.text = error.Message; }

            for (int i = 0; i < data.programs.Length; i++)
                data.programs[i] = MapSelectionReferences.ClearObjectReferences(data.programs[i]);
            ResizeProgramTabs(data.programs.Length);
            selected = Mathf.Min(selected, ProgramCount - 1);
            Show();
            ApplyEditing();
            RefreshFiles();
            initialized = true;
            SaveDraft();
        }

        private void Update()
        {
            if (!initialized) return;
            UpdateProgramMenu();
            if (CanEditBlocks) blockDefaults.Refresh(Workspace);

            if ((Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame) ||
                (Keyboard.current != null && Keyboard.current.anyKey.wasReleasedThisFrame))
                nextCheck = Time.unscaledTime + 0.5f;

            if (Time.unscaledTime < nextCheck) return;
            nextCheck = float.PositiveInfinity;

            string snapshot = Snapshot();
            if (snapshot != lastSnapshot) SaveDraft(snapshot);
        }

        private string Snapshot() => selected < 0 ? null : IsSelectedProgramLocked ? data.programs[selected]
            : UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(Workspace.Workspace));

        private void OnDisable()
        {
            executingBlockHighlight.Clear();
            CloseProgramMenu();
            if (renameSlot >= 0) FinishRenameProgram(null);
            if (!initialized || Workspace == null || Workspace.Workspace == null) return;

            string snapshot = Snapshot();
            if (snapshot != lastSnapshot) SaveDraft(snapshot);

            foreach (var dialog in canvas.GetComponentsInChildren<BaseDialog>())
                Destroy(dialog.gameObject);
        }

        private void Remember(string snapshot = null)
        {
            lastSnapshot = snapshot ?? Snapshot();
            if (selected < 0) return;
            data.programs[selected] = lastSnapshot;
            history.Remember(selected, lastSnapshot);
        }

        internal void CaptureBlockEdit() => SaveDraft();

        internal void UndoBlocks()
        {
            if (!CanEditBlocks) return;
            string previous = history.Undo(selected, Snapshot());
            if (previous == null) return;
            data.programs[selected] = previous;
            Show();
            SaveDraft(feedback: "Изменение отменено.");
        }

        private void Select(int index)
        {
            string snapshot = Snapshot();
            if (snapshot != lastSnapshot) SaveDraft(snapshot);

            selected = index;
            Show();
            ApplyEditing();
            Feedback.text = IsSelectedProgramLocked ? "Программа зафиксирована. Блоки можно выделять и копировать (Ctrl+C)."
                : $"Программа {selected + 1}. Редактирование блоков.";
        }

        internal void SetRobotCount(int count)
        {
            data.EnsureCount(count);
            if (UnitButtons.Length == count) return;
            SaveDraft();
            ResizeProgramTabs(count);
            selected = count - 1;
            Show();
            ApplyEditing();
            Canvas.ForceUpdateCanvases();
            Workspace.CodingArea.GetComponentInParent<ProgrammingWorkspaceZoom>().FrameAll();
            SaveDraft();
        }

        private void ResizeProgramTabs(int count)
        {
            int previous = UnitButtons.Length;
            for (int i = count; i < previous; i++) CloseProgramTab(UnitButtons[i]);
            Array.Resize(ref UnitButtons, count);
            for (int i = previous; i < count; i++)
            {
                var button = Instantiate(UnitButtonPrefab, ProgramTabs);
                BindProgramButton(button);
                UnitButtons[i] = button;
            }
            LayoutProgramTabs();
        }

        private void LayoutProgramTabs()
        {
            int count = ProgramCount;
            for (int i = 0; i < count; i++)
            {
                var rect = (RectTransform)UnitButtons[i].transform;
                rect.anchorMin = new Vector2(i / (float)count, 0);
                rect.anchorMax = new Vector2((i + 1) / (float)count, 1);
                rect.offsetMin = new Vector2(3, 0);
                rect.offsetMax = new Vector2(-3, 0);
            }
        }

        private void BindProgramButton(Button button)
        {
            button.onClick.AddListener(() => Select(Array.IndexOf(UnitButtons, button)));
            var clicks = button.gameObject.AddComponent<ProgramTabClick>();
            clicks.DoubleClicked = () => BeginRenameProgram(Array.IndexOf(UnitButtons, button));
            clicks.RightClicked = eventData => OpenProgramMenu(button, eventData);
        }

        private void Replace(string xml)
        {
            if (!CanEditBlocks) return;
            data.programs[selected] = xml;
            Show();
            SaveDraft();
        }

        private void Show()
        {
            GetComponent<ProgramBlockSelection>()?.ResetSelection();
            executingBlockHighlight.Clear();
            blockFeedback.Clear();
            Workspace.CleanViews();
            if (selected >= 0)
            {
                data.programs[selected] = RetiredBlockCleanup.Update(data.programs[selected]);
                UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(data.programs[selected]), Workspace.Workspace);
                Workspace.BuildViews();
            }
            ValidatePrograms();

            for (int i = 0; i < UnitButtons.Length; i++)
            {
                UnitButtons[i].GetComponentInChildren<Text>().text = ProgramName(i);
                UnitButtons[i].interactable = true;
                UnitButtons[i].image.color = i == selected ? SelectedTabColor : IdleTabColor;
            }

            Remember();
        }

        internal void SaveMapSelection() => SaveDraft(feedback: "Выделение сохранено в блоке.");

        internal void RemoveMapSelection(MapReference reference)
        {
            if (selected < 0 || !CanEditBlocks) return;

            MapSelectionReferences.ClearWorkspace(Workspace.Workspace, reference);
            for (int i = 0; i < data.programs.Length; i++)
                if (i != selected && !IsProgramLocked(i))
                    data.programs[i] = MapSelectionReferences.ClearSaved(data.programs[i], reference);

            SaveDraft(feedback: "Выделение и ссылки на него удалены.");
        }

        private void SaveDraft(string snapshot = null, string feedback = null)
        {
            Remember(snapshot);

            try
            {
                string json = JsonUtility.ToJson(data);
                if (json != lastSavedJson)
                {
                    ProgramStorage.Save(AutosaveName, json);
                    lastSavedJson = json;
                }

                Feedback.text = feedback ?? (selected >= 0 ? $"Программа {selected + 1}. Черновик сохранён." : "Нет программ.");
            }
            catch (IOException error) { Feedback.text = error.Message; }
        }

        private void Save()
        {
            string snapshot = Snapshot();
            if (snapshot != lastSnapshot) SaveDraft(snapshot);

            try
            {
                ProgramStorage.Save(SaveName.text, JsonUtility.ToJson(data));
                RefreshFiles();
                Feedback.text = "Набор программ сохранён.";
            }
            catch (IOException error) { Feedback.text = error.Message; }
        }

        private void Load()
        {
            if (!LoadButton.IsInteractable() || Files.options.Count == 0) return;

            try
            {
                var loaded = BlockProgramSave.Read(ProgramStorage.Load(Files.options[Files.value].text));
                if (accumulation)
                {
                    loaded.EnsureCount(selected + 1);
                    data.programs[selected] = loaded.programs[selected];
                }
                else
                {
                    data = loaded;
                    history.Clear();
                    ResizeProgramTabs(data.programs.Length);
                    selected = Mathf.Min(Mathf.Max(selected, 0), ProgramCount - 1);
                }
                Show();
                ApplyEditing();
                SaveDraft();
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

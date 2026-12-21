using System;
using System.Collections.Generic;
using System.IO;
using Sprint2.Training;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor : MonoBehaviour
    {
        public RuleButton Template;
        public RectTransform Panel;
        public RectTransform Rail;
        public RectTransform Rows;
        public RectTransform Form;
        public RectTransform Popup;
        public RectTransform Options;
        public RectTransform Pins;
        public InputField Title;
        public Text Hint;
        public RuleButton Toggle;
        public RuleButton Close;
        public RuleButton Copy;
        public RuleButton Paste;
        public RuleButton Clear;

        private const string Storage = "Тактика-1";
        private const float Tile = 46, Step = 50;
        private static readonly Color Ink = new Color32(14, 26, 48, 255);
        private static readonly Color Plus = new Color32(48, 78, 110, 255);
        private static readonly Color Blue = new Color32(25, 82, 142, 255);
        private static readonly Color Teal = new Color32(16, 95, 98, 255);
        private static readonly Color Error = new Color32(160, 47, 60, 255);
        private static readonly Color Gold = new Color32(255, 215, 120, 255);
        private static readonly Color Active = new Color32(152, 226, 255, 255);

        private readonly List<RuleButton> tabs = new();
        private RuleBook book;
        private RuleProgram clipboard;
        private int selected;
        private bool expanded = true;
        private bool dragging;
        private CanvasGroup lessonInput;
        private float hideHint;
        private Vector2 lastSize;
        private RectTransform Root => (RectTransform)transform;
        private RuleProgram Current => book.Programs[selected];

        internal event Action<int> ProgramDeleted;
        internal event Action BlockPlaced;
        internal event Action MarkerDeleted;
        internal event Action ButtonClicked;
        internal bool Picking => placePoint != null;
        internal bool Busy => Picking || moving != null || reorderSource != null;
        internal string ProgramName(int slot) => book.Programs[slot].Name;
        internal int ProgramCount => book.Programs.Count;

        internal int CardProgram(int kind) => book.CardProgram(kind);

        internal void SetCardProgram(int kind, int slot)
        {
            book.SetCardProgram(kind, slot);
            Save();
        }

        private void Start()
        {
            Hint.supportRichText = false;
            training = TrainingSession.Active;
            practice = TrainingSession.Practice;
            if (training)
            {
                lessonInput = GetComponent<CanvasGroup>();
                if (lessonInput == null) lessonInput = gameObject.AddComponent<CanvasGroup>();
            }
            OpenBook(ProgramStorage.Load);
            Title.onEndEdit.AddListener(Rename);
            Bind(Toggle, "Fold", "Свернуть / развернуть", () => Show(Picking || !expanded));
            Bind(Close, "Close", null, () => Show(false));
            Bind(Copy, "Copy", "Копировать программу", () => { clipboard = Current.Copy(); Paste.interactable = true; Notify("Скопировано"); });
            Bind(Paste, "Paste", "Вставить программу", () =>
            {
                if (Current.Lines.Count == 0) PasteLines();
                else Confirm(Paste.Rect, "Заменить строки?", PasteLines);
            });
            Bind(Clear, "Clear", "Очистить программу", () =>
                Confirm(Clear.Rect, "Очистить программу?", () => { Current.Lines.Clear(); Changed(); }));
            if (!training) CreateUpdateButton();
            Paste.interactable = false;
            if (Foundation)
            {
                Copy.gameObject.SetActive(false);
                Paste.gameObject.SetActive(false);
                Clear.gameObject.SetActive(false);
                Title.readOnly = true;
                var scroll = (RectTransform)Rows.parent;
                scroll.offsetMin = new Vector2(scroll.offsetMin.x, 11);
            }
            Canvas.ForceUpdateCanvases();
            RebuildPins();
            Refresh();
        }

        private void Update()
        {
            if (training)
            {
                bool allow = !TrainingHud.InputHeld;
                if (lessonInput != null && lessonInput.interactable != allow)
                {
                    lessonInput.interactable = allow;
                    lessonInput.blocksRaycasts = allow;
                }
                if (!allow) return;
            }
            if (!Foundation) UpdateObjectMarks();
            if (Foundation) UpdateTraining();
            else if (InCourse) UpdateCourse();
            if (lastSize != Root.rect.size) Refresh();
            if (Time.unscaledTime >= hideHint && HintBox.gameObject.activeSelf) HideHint();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (reorderSource != null) CancelReorder();
                else if (Picking) CancelPick();
                else if (Popup.gameObject.activeSelf && Form.gameObject.activeSelf) HideOptions();
                else if (MenuOpen) Dismiss();
                else if (!Title.isFocused) Show(!expanded);
            }
            if (draftPath != null && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                FinishPath();
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var screen = mouse.position.ReadValue();
                UpdateConditionButtons(screen, Time.unscaledDeltaTime);
                UpdateRowDeletes(screen, Time.unscaledDeltaTime);
                if (cursorHint) PositionCursorHint(screen);
            }
            if (reorderSource != null && mouse != null)
                UpdateReorder(mouse.position.ReadValue(), mouse.leftButton.isPressed, mouse.leftButton.wasReleasedThisFrame);
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && MenuOpen)
            {
                var screen = mouse.position.ReadValue();
                if (!Contains(Popup, screen) && !Contains(Form, screen)) Dismiss();
            }
            if (mouse != null && mouse.leftButton.isPressed && tabPressed >= 0 &&
                Vector2.Distance(mouse.position.ReadValue(), pressAt) >= 5)
                tabs[tabPressed].Dragged = true;
        }

        private void PasteLines()
        {
            Current.Lines = clipboard.Copy().Lines;
            Changed();
        }

        private void Rename(string text)
        {
            string value = text.Trim();
            if (!Title.wasCanceled && value.Length != 0 && value != Current.Name)
            {
                Current.Name = value;
                Save();
            }
            Title.SetTextWithoutNotify(Current.Name);
        }

        private void OpenBook(Func<string, string> read)
        {
            workshopDirty = true;
            if (training && !practice)
            {
                book = new RuleBook();
                var draft = book.Add();
                if (Foundation) FoundationDraft.Prepare(draft, TrainingSession.EntryStage);
                expanded = false;
            }
            else
            {
                try
                {
                    string json = practice ? TrainingSession.TakeRetryDraft() ?? read(PracticeStorage) : read(Storage);
                    book = ParseBook(json, practice);
                }
                catch (Exception e) when (e is IOException or ArgumentException) { Debug.LogWarning(e.Message); }

                if (practice)
                {
                    var squad = book as PracticeRuleBook ?? new PracticeRuleBook();
                    bool fresh = squad.Programs.Count == 0;
                    book = squad;
                    squad.EnsureSquad();
                    if (fresh)
                    {
                        squad.Add().Name = "Пустая программа";
                        AddEarnedTactic();
                    }
                }
                else
                {
                    book ??= new RuleBook();
                    if (ProgramCount == 0) book.AddStarters();
                }
                expanded = !practice;
            }
        }

        private void Save()
        {
            workshopDirty = courseRulesChanged = true;
            if (training) LessonRevision++;
            WriteBook(ProgramStorage.Save);
            if (Multiplayer.LanSession.Client)
                Multiplayer.LanSession.Exchange.Submit(new Multiplayer.PlayerOrder
                    { Action = Multiplayer.ActionType.Markers, Points = book.Points });
        }

        private void WriteBook(Action<string, string> write)
        {
            if (training && !practice) return;
            try { write(practice ? PracticeStorage : Storage, JsonUtility.ToJson(book)); }
            catch (IOException e) { Notify(e.Message); }
        }

        private void Changed()
        {
            Save();
            Refresh();
        }

        private void Refresh()
        {
            CancelReorder();
            workshopDirty = courseRulesChanged = true;
            lastSize = Root.rect.size;
            Dismiss();
            HideHint();
            Title.SetTextWithoutNotify(Current.Name);
            selectedVersion = Current.Version;
            DrawTabs();
            DrawRows();
            Visibility();
        }

        private void Show(bool value)
        {
            expanded = value;
            CancelPick();
            Dismiss();
            Visibility();
        }

        internal void SetDragging(bool value)
        {
            if (dragging == value) return;
            dragging = value;
            Rail.parent.GetComponent<ScrollRect>().vertical = !value;
            if (value) { Dismiss(); HideHint(); }
            Visibility();
        }

        private void Visibility()
        {
            bool editing = Foundation ? TrainingCanEdit : !training || practice || courseEditorOpened;
            Panel.gameObject.SetActive(editing && expanded && !dragging && !Picking && moving == null);
            Toggle.gameObject.SetActive(editing);
            Rail.parent.gameObject.SetActive(!Picking && (Foundation
                ? TrainingSession.Stage != TrainingStage.PlaceRobot && !ObservingHazard : editing));
            Toggle.Icon.Set(Picking ? "Close" : expanded ? "Fold" : "Open");
            Pins.gameObject.SetActive(!dragging && !Foundation);
            if (practice)
            {
                LayoutPracticeRail();
                TrainingHud.SyncPracticeClock();
            }
        }

        internal void SendOrder(Multiplayer.PlayerOrder order)
        {
            if (order.Slot >= 0)
            {
                order.Program = JsonUtility.ToJson(book.Programs[order.Slot]);
                order.Points = book.Points;
            }
            Multiplayer.LanSession.Exchange.Submit(order);
        }

        internal Model.RobotProgram Snapshot(int slot)
        {
            var program = book.Programs[slot];
            var error = program.Error(book);
            if (error == null) return RuleCompiler.Compile(program, book);
            if (practice) TrainingHud.ReportPracticeInput(error);
            else Notify("Программа не назначена.\n" + error);
            return null;
        }

        internal bool Covers(Vector2 screen) => OverPathTools(screen) || Contains(Panel, screen) || Contains(Popup, screen) || Contains(Form, screen)
            || Contains(Toggle.Rect, screen) || Contains((RectTransform)Rail.parent, screen);

        private static bool Contains(RectTransform rect, Vector2 screen) =>
            rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, screen);

        private void Click(Action action)
        {
            HideHint();
            action();
            ButtonClicked?.Invoke();
        }

        private void Bind(RuleButton button, string symbol, string tip, Action click)
        {
            button.Icon.Set(symbol);
            button.onClick.AddListener(() => Click(click));
            if (tip != null) Tooltip(button, () => tip);
        }

        // The territory score occupies the first 102 canvas units.
        private float EditorTop => training ? Mathf.Max(110, TrainingHud.CardBottom + 6) : 110;

        internal void Notify(string text)
        {
            if (!HintBox.gameObject.activeSelf || Hint.text != text) HintShown?.Invoke();
            HideHint();
            HintBox.gameObject.SetActive(true);
            HintBox.GetComponent<Image>().color = Ink;
            Hint.color = Color.white;
            Hint.fontStyle = FontStyle.Normal;
            Hint.text = text;
            float top = EditorTop + (draftPath == null ? 0 : 42);
            HintBox.anchoredPosition = new Vector2((Root.rect.width - HintBox.rect.width) / 2, -top);
            hideHint = Time.unscaledTime + 2.5f;
        }
    }
}

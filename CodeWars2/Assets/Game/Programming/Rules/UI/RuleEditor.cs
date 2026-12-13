using System;
using System.Collections.Generic;
using System.IO;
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
        private float hideHint;
        private Vector2 lastSize;
        private RectTransform Root => (RectTransform)transform;
        private RuleProgram Current => book.Programs[selected];

        internal event Action<int> ProgramDeleted;
        internal event Action BlockPlaced;
        internal event Action ButtonClicked;
        internal bool Picking => placePoint != null;
        internal bool Busy => Picking || moving != null || reorderSource != null;
        internal string ProgramName(int slot) => book.Programs[slot].Name;
        internal int ProgramCount => book.Programs.Count;

        private void Start()
        {
            try
            {
                string json = ProgramStorage.Load(Storage);
                if (json != "null") book = JsonUtility.FromJson<RuleBook>(json);
            }
            catch (Exception e) when (e is IOException or ArgumentException) { Debug.LogWarning(e.Message); }

            book ??= new RuleBook();
            if (ProgramCount == 0) book.Add();
            Title.onEndEdit.AddListener(Rename);
            Bind(Toggle, "Fold", "Свернуть / развернуть", () => Show(Picking || !expanded));
            Bind(Close, "Close", "Закрыть редактор", () => Show(false));
            Bind(Copy, "Copy", "Копировать программу", () => { clipboard = Current.Copy(); Paste.interactable = true; Notify("Скопировано"); });
            Bind(Paste, "Paste", "Вставить программу", () =>
            {
                if (Current.Lines.Count == 0) PasteLines();
                else Confirm(Paste.Rect, "Заменить строки?", PasteLines);
            });
            Bind(Clear, "Clear", "Очистить программу", () =>
                Confirm(Clear.Rect, "Очистить программу?", () => { Current.Lines.Clear(); Changed(); }));
            Paste.interactable = false;
            Canvas.ForceUpdateCanvases();
            RebuildPins();
            Refresh();
        }

        private void Update()
        {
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
            var mouse = Mouse.current;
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

        private void Save()
        {
            try { ProgramStorage.Save(Storage, JsonUtility.ToJson(book)); }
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
            lastSize = Root.rect.size;
            Dismiss();
            HideHint();
            Title.SetTextWithoutNotify(Current.Name);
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
            Panel.gameObject.SetActive(expanded && !dragging && !Picking && moving == null);
            Toggle.Icon.Set(Picking ? "Close" : expanded ? "Fold" : "Open");
            Pins.gameObject.SetActive(!dragging);
        }

        internal Model.RobotProgram Snapshot(int slot)
        {
            var program = book.Programs[slot];
            var error = program.Error(book);
            if (error != null)
            {
                Notify("Программа не назначена.\n" + error);
                return null;
            }

            return RuleCompiler.Compile(program, book);
        }

        internal bool Covers(Vector2 screen) => Contains(Panel, screen) || Contains(Popup, screen) || Contains(Form, screen)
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
            Tooltip(button, () => tip);
        }

        private void Tooltip(RuleButton b, Func<string> value)
        {
            b.Hover = () =>
            {
                if (dragging || Busy || MenuOpen || HintBox.gameObject.activeSelf && !float.IsPositiveInfinity(hideHint)) return;
                Hint.text = value();
                HintBox.gameObject.SetActive(true);
                hideHint = float.PositiveInfinity;
                PositionBy(HintBox, b.Rect);
            };
            b.Leave = () => { if (float.IsPositiveInfinity(hideHint)) HideHint(); };
        }

        private RectTransform HintBox => (RectTransform)Hint.transform.parent;
        private void HideHint() => HintBox.gameObject.SetActive(false);

        internal void Notify(string text)
        {
            HintBox.gameObject.SetActive(true);
            Hint.text = text;
            HintBox.anchoredPosition = new Vector2((Root.rect.width - HintBox.rect.width) / 2, -110);
            hideHint = Time.unscaledTime + 2.5f;
        }
    }
}

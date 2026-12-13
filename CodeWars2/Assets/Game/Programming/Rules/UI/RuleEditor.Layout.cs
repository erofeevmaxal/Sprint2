using System;
using UnityEngine;
using Sprint2.Training;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private int tabPressed = -1;
        private Vector2 pressAt;

        internal int PressTab(Vector2 screen)
        {
            if (Busy || MenuOpen || !Contains((RectTransform)Rail.parent, screen)) return -1;
            pressAt = screen;
            return tabPressed = tabs.FindIndex(b => Contains(b.Rect, screen));
        }

        internal void ReleaseTab() => tabPressed = -1;

        private void DrawTabs()
        {
            ResetChildren(Rail);
            tabPressed = -1;
            tabs.Clear();
            float y = 0;
            for (int i = 0; i < ProgramCount; i++)
            {
                int slot = i;
                var tab = ButtonAt(Rail, 0, y, 50, 42, (slot + 1).ToString(), Color.clear,
                    () => Select(slot), "Ribbon");
                tab.Icon.transform.SetAsFirstSibling();
                tab.Icon.rectTransform.sizeDelta = tab.Rect.sizeDelta;
                tab.Icon.color = slot == selected ? Active : Ink;
                tab.targetGraphic = tab.Icon;
                tab.Caption.color = slot == selected ? Ink : Color.white;
                tab.Caption.rectTransform.anchoredPosition = new Vector2(-6, 0);
                tab.Caption.resizeTextForBestFit = false;
                tab.Caption.fontSize = 16;
                if (!Foundation) tab.Context = () => Click(() => Menu(tab.Rect,
                    ("Переименовать", () => { Select(slot); FocusTitle(); }),
                    ("Удалить программу", () => Confirm(tab.Rect, "Удалить программу?", () =>
                    {
                        if (book is PracticeRuleBook squad) squad.ForgetSlot(slot);
                        book.Programs.RemoveAt(slot);
                        ProgramDeleted?.Invoke(slot);
                        if (ProgramCount == 0) book.Add();
                        selected = Mathf.Clamp(selected > slot ? selected - 1 : selected, 0, ProgramCount - 1);
                        Changed();
                    }))));
                Tooltip(tab, () => TabTooltip(slot));
                tabs.Add(tab);
                y += 47;
            }
            RuleButton add = null;
            add = ButtonAt(Rail, 3, y, Tile, Tile, "", Plus, () => NewProgram(add), "Add");
            add.gameObject.SetActive(!Foundation);
            Tooltip(add, () => "Новая программа");
            float railHeight = Foundation ? y : y + Tile;
            Rail.sizeDelta = new Vector2(52, railHeight);
            var view = (RectTransform)Rail.parent;
            view.sizeDelta = new Vector2(52, Mathf.Min(railHeight, Mathf.Max(100, Root.rect.height - 192)));
        }

        private void Select(int slot)
        {
            if (Foundation && slot != TrainingSlot) return;
            selected = slot;
            expanded = true;
            Rows.anchoredPosition = Vector2.zero;
            Refresh();
        }

        private void FocusTitle()
        {
            Title.Select();
            Title.ActivateInputField();
        }

        private static void ResetChildren(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }

        private RuleButton ButtonAt(RectTransform parent, float x, float y, float width, float height,
            string text, Color color, Action click, string icon = null)
        {
            var button = Instantiate(Template, parent);
            button.Rect.sizeDelta = new Vector2(width, height);
            button.Rect.anchoredPosition = new Vector2(x, -y);
            button.image.color = color;
            button.Caption.text = text;
            button.Icon.gameObject.SetActive(icon != null);
            if (icon != null) button.Icon.Set(icon);
            if (click == null) button.image.raycastTarget = false;
            else button.onClick.AddListener(() => Click(click));
            button.gameObject.SetActive(true);
            return button;
        }

        private void DrawRows()
        {
            workshopTile = workshopField = null;
            tiles.Clear();
            ResetChildren(Rows);
            float maxWidth = Mathf.Min(630, Root.rect.width - 92);
            int perLine = Mathf.Max(2, Mathf.FloorToInt((maxWidth - 118) / Step));
            float width = 270, y = 0;
            bool afterAlways = false;
            for (int i = 0; i < Current.Lines.Count; i++)
            {
                int index = i;
                var line = Current.Lines[index];
                RuleButton number = null;
                number = ButtonAt(Rows, 0, y, 25, Tile, (index + 1).ToString(), Ink, () => RowMenu(line, index, number.Rect));
                string tip = afterAlways ? "Строка после «Всегда» не сработает." : "Порядок и удаление строки";
                if (afterAlways) number.Caption.color = Gold;
                afterAlways |= line.Test.Kind == BlockKind.Always;
                if (FocusRowButton(index, -1, WorkshopPart.Priority)) MarkWorkshopButton(number);
                if (Foundation && (TrainingSession.Stage != TrainingStage.DefeatRobot || Current.Lines.Count != 2))
                    number.interactable = false;
                else
                {
                    number.Press = screen => BeginReorder(number, line, null, screen);
                    Tooltip(number, () => tip);
                }
                Tag(28, y, "если", Blue);
                DrawTile(line, line.Test, true, 50, y);
                Tag(99, y, "то", Teal);
                for (int column = 0; column <= line.Actions.Count; column++)
                {
                    if (column > 0 && column % perLine == 0) y += Step;
                    float x = 121 + column % perLine * Step;
                    width = Mathf.Max(width, x + Tile);
                    if (column == line.Actions.Count)
                    {
                        if (!Foundation || (line.Test.Kind != BlockKind.Empty && line.Actions.Count == 0))
                            AddAction(line, x, y);
                    }
                    else DrawTile(line, line.Actions[column], false, x, y);
                }
                y += Step + 2;
            }

            var add = ButtonAt(Rows, 0, y, Tile, Tile, "", Plus, () =>
            {
                Current.Lines.Add(new RuleLine());
                Changed();
                Rows.anchoredPosition = new Vector2(0, Mathf.Max(0, Rows.rect.height - ((RectTransform)Rows.parent).rect.height));
            }, "Add");
            add.gameObject.SetActive(!Foundation || Current.Lines.Count == 0 ||
                (TrainingSession.Stage == TrainingStage.DefeatRobot && Current.Lines.Count < 2));
            if (FocusRowButton(Current.Lines.Count, -1, WorkshopPart.Row)) MarkWorkshopButton(add);
            Tooltip(add, () => "Добавить строку");
            Rows.sizeDelta = new Vector2(width, y + (add.gameObject.activeSelf ? Tile : 0));
            float height = Mathf.Min(Rows.rect.height, Mathf.Max(110, Root.rect.height - 305));
            Panel.sizeDelta = new Vector2(width + 24, height + (Foundation ? 65 : 106));
            Clear.interactable = Current.Lines.Count > 0;
        }

        private void Tag(float x, float y, string caption, Color color)
        {
            var tag = ButtonAt(Rows, x, y, 19, Tile, caption, color, null);
            tag.Caption.fontSize = 11;
            tag.Caption.rectTransform.sizeDelta = new Vector2(44, 18);
            tag.Caption.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
        }
    }
}

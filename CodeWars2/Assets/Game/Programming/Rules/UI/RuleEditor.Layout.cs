using System;
using UnityEngine;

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
                tab.Context = () => Click(() => Menu(tab.Rect,
                    ("Переименовать", () => { Select(slot); FocusTitle(); }),
                    ("Удалить программу", () => Confirm(tab.Rect, "Удалить программу?", () =>
                    {
                        book.Programs.RemoveAt(slot);
                        ProgramDeleted?.Invoke(slot);
                        if (ProgramCount == 0) book.Add();
                        selected = Mathf.Clamp(selected > slot ? selected - 1 : selected, 0, ProgramCount - 1);
                        Changed();
                    }))));
                Tooltip(tab, () => ProgramName(slot));
                tabs.Add(tab);
                y += 47;
            }
            var add = ButtonAt(Rail, 3, y, Tile, Tile, "", Plus, () =>
            {
                book.Add();
                Select(ProgramCount - 1);
                Save();
                Rail.anchoredPosition = new Vector2(0, Mathf.Max(0, Rail.rect.height - ((RectTransform)Rail.parent).rect.height));
                FocusTitle();
            }, "Add");
            Tooltip(add, () => "Новая программа");
            Rail.sizeDelta = new Vector2(52, y + Tile);
            var view = (RectTransform)Rail.parent;
            view.sizeDelta = new Vector2(52, Mathf.Min(y + Tile, Mathf.Max(100, Root.rect.height - 192)));
        }

        private void Select(int slot)
        {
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
            foreach (Transform child in parent)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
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
                number.Press = screen => BeginReorder(number, line, null, screen);
                string tip = afterAlways ? "Строка после «Всегда» не сработает." : "Порядок и удаление строки";
                if (afterAlways) number.Caption.color = Gold;
                Tooltip(number, () => tip);
                afterAlways |= line.Test.Kind == BlockKind.Always;
                Tag(28, y, "если", Blue);
                DrawTile(line, line.Test, true, 50, y);
                Tag(99, y, "то", Teal);
                for (int column = 0; column <= line.Actions.Count; column++)
                {
                    if (column > 0 && column % perLine == 0) y += Step;
                    float x = 121 + column % perLine * Step;
                    width = Mathf.Max(width, x + Tile);
                    if (column == line.Actions.Count) AddAction(line, x, y);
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
            Tooltip(add, () => "Добавить строку");
            Rows.sizeDelta = new Vector2(width, y + Tile);
            float height = Mathf.Min(Rows.rect.height, Mathf.Max(110, Root.rect.height - 305));
            Panel.sizeDelta = new Vector2(width + 24, height + 106);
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

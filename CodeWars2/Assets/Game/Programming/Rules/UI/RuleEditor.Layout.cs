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
                    ("Удалить программу", () =>
                    {
                        book.RemoveProgram(slot);
                        ProgramDeleted?.Invoke(slot);
                        if (ProgramCount == 0) book.Add();
                        selected = Mathf.Clamp(selected > slot ? selected - 1 : selected, 0, ProgramCount - 1);
                        Changed();
                    })));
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
            actionEnds.Clear();
            conditionButtons.Clear();
            rowDeletes.Clear();
            ResetChildren(Rows);
            float maxWidth = Mathf.Min(630, Root.rect.width - 92);
            float width = 270, y = 0;
            bool afterAlways = false;
            for (int i = 0; i < Current.Lines.Count; i++)
            {
                int index = i;
                var line = Current.Lines[index];
                var number = ButtonAt(Rows, 0, y, 25, Tile, (index + 1).ToString(), Ink, null);
                number.image.raycastTarget = true;
                if (afterAlways) number.Caption.color = Gold;
                afterAlways |= line.Test.Kind == BlockKind.Always && !line.Paired;
                if (FocusRowButton(index, -1, WorkshopPart.Priority)) MarkWorkshopButton(number);
                if (Foundation && (TrainingSession.Stage != TrainingStage.DefeatRobot || Current.Lines.Count != 2))
                    number.interactable = false;
                else number.Press = screen => BeginReorder(number, line, null, screen);

                var when = Tag(28, y, "если", Blue);
                if (!Foundation) AddRowDelete(number.Rect, when, line);
                DrawTile(line, line.Test, true, 50, y);
                RuleButton addCondition = null;
                float start = 121;
                if (line.Paired)
                {
                    Tag(99, y, "и", Blue);
                    DrawTile(line, line.Second, true, 121, y);
                    start += 71;
                }
                else if (!Foundation && (!InCourse || CourseTaskNow == CourseTask.Reinforcement) &&
                    line.Test.Kind != BlockKind.Empty)
                {
                    addCondition = AddTile(50 + Step, y, source => AddCondition(line, source));
                    start += Step;
                }
                if (InCourse && CourseTaskNow == CourseTask.Reinforcement)
                    FocusConditionPair(index, line, addCondition);
                Tag(start - 22, y, "то", Teal);
                int perLine = Mathf.Max(1, Mathf.FloorToInt((maxWidth - start + 3) / Step));
                bool canAdd = !line.Actions.Exists(action => action.Kind == BlockKind.Stop) &&
                    (!Foundation || line.Test.Kind != BlockKind.Empty && line.Actions.Count == 0);
                int columns = line.Actions.Count + (canAdd ? 1 : 0);
                for (int column = 0; column < columns; column++)
                {
                    if (column > 0 && column % perLine == 0) y += Step;
                    float x = start + column % perLine * Step;
                    width = Mathf.Max(width, x + Tile);
                    if (column == line.Actions.Count) AddAction(line, x, y);
                    else DrawTile(line, line.Actions[column], false, x, y);
                }

                if (addCondition != null)
                    conditionButtons.Add(new ConditionButton(Rows, tiles[line.Test].Rect, addCondition.Rect));
                y += Step + 2;
            }

            rowsEnd = y;
            var add = ButtonAt(Rows, 0, y, Tile, Tile, "", Plus, () =>
            {
                Current.Lines.Add(new RuleLine());
                Changed();
                if (Current.Lines.Count == 2 && !training)
                    QueueHint(Tip.SecondLine);
                Rows.anchoredPosition = new Vector2(Rows.anchoredPosition.x,
                    Mathf.Max(0, Rows.rect.height - ((RectTransform)Rows.parent).rect.height));
            }, "Add");
            add.gameObject.SetActive(!Foundation || Current.Lines.Count == 0 ||
                (TrainingSession.Stage == TrainingStage.DefeatRobot && Current.Lines.Count < 2));
            if (FocusRowButton(Current.Lines.Count, -1, WorkshopPart.Row)) MarkWorkshopButton(add);
            Rows.sizeDelta = new Vector2(width, y + (add.gameObject.activeSelf ? Tile : 0));
            float height = Mathf.Min(Rows.rect.height, Mathf.Max(110, Root.rect.height - 305));
            Rows.anchoredPosition = new Vector2(0, Rows.anchoredPosition.y);
            Panel.sizeDelta = new Vector2(width + 24, height + (Foundation ? 65 : 106));
            Clear.interactable = Current.Lines.Count > 0;
        }

        private RuleButton Tag(float x, float y, string caption, Color color)
        {
            var tag = ButtonAt(Rows, x, y, 19, Tile, caption, color, null);
            tag.Caption.fontSize = 11;
            tag.Caption.rectTransform.sizeDelta = new Vector2(44, 18);
            tag.Caption.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
            return tag;
        }
    }
}

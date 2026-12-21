using System;
using Sprint2.Training;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private static readonly Color Item = new Color32(23, 41, 72, 255);
        private static readonly Color Field = new Color32(26, 51, 82, 255);
        private static readonly Color Done = new Color32(169, 234, 130, 255);
        private RectTransform openField;
        private RuleBlock parameterBlock;
        private bool MenuOpen => Popup.gameObject.activeSelf || Form.gameObject.activeSelf;

        private void HideOptions()
        {
            if (training) LessonRevision++;
            Popup.gameObject.SetActive(false);
            openField = null;
        }

        private void Dismiss()
        {
            HideOptions();
            Form.gameObject.SetActive(false);
            parameterBlock = null;
            workshopField = null;
        }

        private void PositionBy(RectTransform rect, RectTransform source)
        {
            var pos = (Vector2)Root.InverseTransformPoint(source.TransformPoint(source.rect.max));
            float x = pos.x - Root.rect.xMin + 5;
            if (x + rect.rect.width > Root.rect.width) x -= source.rect.width + rect.rect.width + 10;
            float y = Root.rect.yMax - pos.y;
            float margin = training ? TrainingHud.CardBottom + 4 : 4;
            rect.anchoredPosition = new Vector2(Mathf.Clamp(x, 4, Mathf.Max(4, Root.rect.width - rect.rect.width - 4)),
                -Mathf.Clamp(y, margin, Mathf.Max(margin, Root.rect.height - rect.rect.height - 98)));
        }

        private void PlaceBelow(RectTransform panel, RectTransform source, float width, float height, float gap)
        {
            var top = Root.InverseTransformPoint(source.TransformPoint(new Vector2(source.rect.xMin, source.rect.yMax)));
            float left = Mathf.Clamp(top.x - Root.rect.xMin, 5, Mathf.Max(5, Root.rect.width - width - 5));
            float margin = training ? TrainingHud.CardBottom + 5 : 5;
            float above = Root.rect.yMax - top.y - gap;
            float below = Root.rect.height - above - source.rect.height - gap * 2;
            bool up = height > below - 5 && above - margin > below - 5;
            if (panel == Popup) height = Mathf.Min(height, Mathf.Max(1, up ? above - margin : below - 5));
            panel.sizeDelta = new Vector2(width, height);
            float y = up ? above - height : Root.rect.height - below;
            panel.anchoredPosition = new Vector2(left, -Mathf.Clamp(y, margin, Mathf.Max(margin, Root.rect.height - height - 5)));
        }

        private void Menu(RectTransform source, params (string Name, Action Click)[] items)
        {
            Dismiss();
            ShowOptions(source, items, null);
        }

        private bool OpenOptions(RectTransform source, bool dropdown)
        {
            if (openField == source && dropdown)
            {
                HideOptions();
                return false;
            }

            openField = source;
            if (training) LessonRevision++;
            HideHint();
            ResetChildren(Options);
            Popup.gameObject.SetActive(true);
            return true;
        }

        private void ShowOptions(RectTransform source, (string Name, Action Click)[] items, string selected)
        {
            bool dropdown = selected != null;
            if (!OpenOptions(source, dropdown)) return;
            float width = dropdown ? Mathf.Max(source.rect.width, 195) : 204;
            float inset = dropdown ? 1 : 5;
            float step = dropdown ? 26 : 34;
            float y = inset, selectedY = 0;
            foreach (var item in items)
            {
                if (item.Name == null) continue;
                bool chosen = selected == item.Name;
                if (chosen) selectedY = y;
                var option = ButtonAt(Options, inset, y, width - inset * 2, step - (dropdown ? 0 : 2),
                    item.Name, chosen ? Active : dropdown ? Field : Item, () => { HideOptions(); item.Click(); });
                if (dropdown) option.image.sprite = null;
                LeftText(option, width - inset * 2 - 20);
                if (chosen) option.Caption.color = Ink;
                else if (item.Name.StartsWith("Удалить")) option.Caption.color = new Color32(255, 164, 174, 255);
                bool guided = ShowWorkshopFocus && (source == workshopTile || source == workshopField) &&
                    item.Name == ExpectedOption();
                if (guided) MarkTrainingChoice(option);
                if (!chosen && !guided)
                {
                    option.Hover = () => option.image.color = new Color32(39, 80, 113, 255);
                    option.Leave = () => option.image.color = dropdown ? Field : Item;
                }
                y += step;
            }

            float total = y + inset;
            Options.sizeDelta = new Vector2(width, total);
            PlaceBelow(Popup, source, width, Mathf.Min(total, step * 9 + inset * 2), dropdown ? 1 : 4);
            Options.anchoredPosition = new Vector2(0, Mathf.Clamp(selectedY - step * 3, 0,
                Mathf.Max(0, total - Popup.rect.height)));
        }

        private static void LeftText(RuleButton button, float width)
        {
            button.Caption.alignment = TextAnchor.MiddleLeft;
            button.Caption.resizeTextMaxSize = 13;
            button.Caption.rectTransform.sizeDelta = new Vector2(width, button.Rect.sizeDelta.y);
        }

        private void Confirm(RectTransform source, string caption, Action yes) =>
            Menu(source, (caption, () => { Dismiss(); yes(); }), ("Отмена", Dismiss));

        private void AddCondition(RuleLine line, RectTransform source)
        {
            if (line.Test.Kind == BlockKind.Signal)
            {
                line.Second = new RuleBlock();
                Choose(source, line, line.Second, true);
                return;
            }

            line.Second = new RuleBlock(BlockKind.Signal);
            Changed();
            BlockPlaced?.Invoke();
            Parameters(tiles[line.Second].Rect, line, line.Second, true);
        }
    }
}

using System;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private const string DirectionLabel = "Конкретное направление";
        private static readonly string[] TurnModes = { "Абсолютный поворот", "Относительно робота" };

        private static void ShowArrow(RuleButton button, TurnDirection direction)
        {
            button.Icon.Set("Direction");
            button.Icon.rectTransform.localRotation = Quaternion.Euler(0, 0, -45 * (int)direction);
        }

        private void DirectionRow(RuleBlock block, float y, Action done)
        {
            LeftText(ButtonAt(Form, 10, y, 74, 33, "Направление", Color.clear, null), 74);
            RuleButton field = null;
            field = ButtonAt(Form, 88, y, 160, 33, "", Field,
                () => DirectionPopup(field.Rect, block, done), "Direction");
            ShowArrow(field, block.Direction);
        }

        private void DirectionPopup(RectTransform source, RuleBlock block, Action done)
        {
            if (!OpenOptions(source, true)) return;

            const int size = 160;
            Options.sizeDelta = new Vector2(size, size);
            Options.anchoredPosition = Vector2.zero;
            PlaceBelow(Popup, source, size, size, 1);

            Arrow(0, 0, TurnDirection.UpLeft);
            Arrow(1, 0, TurnDirection.Up);
            Arrow(2, 0, TurnDirection.UpRight);
            Arrow(0, 1, TurnDirection.Left);
            Arrow(2, 1, TurnDirection.Right);
            Arrow(0, 2, TurnDirection.DownLeft);
            Arrow(1, 2, TurnDirection.Down);
            Arrow(2, 2, TurnDirection.DownRight);

            void Arrow(int column, int row, TurnDirection direction)
            {
                bool selected = direction == block.Direction;
                var button = ButtonAt(Options, 7 + column * 50, 7 + row * 50, 46, 46, "",
                    selected ? Active : Field, () =>
                    {
                        block.Direction = direction;
                        HideOptions();
                        done();
                    }, "Direction");
                ShowArrow(button, direction);
                if (selected) button.Icon.color = Ink;
            }
        }
    }
}

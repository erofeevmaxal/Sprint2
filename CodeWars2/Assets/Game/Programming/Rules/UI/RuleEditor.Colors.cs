using System;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private static readonly string[] SignalNames = { "Красный", "Зелёный", "Синий", "Жёлтый", "Фиолетовый", "Оранжевый" };
        private static readonly string[] ModeNames = { "Включить", "Выключить", "На время" };
        private static readonly Color[] SignalColors =
        {
            new Color32(255, 104, 119, 255), new Color32(106, 250, 159, 255), new Color32(109, 202, 255, 255),
            new Color32(255, 227, 87, 255), new Color32(214, 159, 255, 255), new Color32(255, 167, 80, 255)
        };

        private static (string, Action)[] Choices(string[] names, Action<int> select)
        {
            var options = new (string, Action)[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int value = i;
                options[i] = (names[i], () => select(value));
            }
            return options;
        }

        private void SignalRow(RuleBlock block, float y, Action done)
        {
            LeftText(ButtonAt(Form, 10, y, 74, 33, "Сигнал", Color.clear, null), 74);
            for (int i = 0; i < SignalColors.Length; i++)
            {
                var color = (SignalColor)i;
                var chip = ButtonAt(Form, 88 + i * 27, y + 4, 24, 24, "", SignalColors[i],
                    () => { block.Signal = color; done(); }, block.Signal == color ? "Always" : null);
                chip.image.sprite = null;
                chip.Icon.rectTransform.sizeDelta = new Vector2(17, 17);
                chip.Icon.color = Ink;
            }
        }
    }
}

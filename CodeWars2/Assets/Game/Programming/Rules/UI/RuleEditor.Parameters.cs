using System;
using System.Collections.Generic;
using UnityEngine;
using static Sprint2.Programming.Rules.BlockKind;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private void Parameters(RectTransform source, RuleLine line, RuleBlock block, bool test)
        {
            Dismiss();
            HideHint();
            ResetChildren(Form);
            Form.gameObject.SetActive(true);
            parameterBlock = block;
            workshopField = null;
            float y = 10;
            var kind = block.Kind;

            void RefreshParameters()
            {
                Changed();
                Parameters(tiles[block].Rect, line, block, test);
            }

            void FieldRow(string label, string value, (string, Action)[] options)
            {
                var title = ButtonAt(Form, 10, y, 74, 33, label, Color.clear, null);
                LeftText(title, 74);

                RuleButton field = null;
                field = ButtonAt(Form, 88, y, 160, 33, value, Field,
                    () => ShowOptions(field.Rect, options, value), "Down");
                LeftText(field, 128);
                field.Caption.rectTransform.anchoredPosition = new Vector2(-6, 0);
                field.Icon.rectTransform.sizeDelta = new Vector2(14, 14);
                field.Icon.rectTransform.anchoredPosition = new Vector2(71, 0);
                if (ShowWorkshopFocus && step.Block(Current) == block && ExpectedField() == label)
                {
                    MarkTrainingChoice(field);
                    workshopField = field.Rect;
                }
                y += 41;
            }

            FieldRow(test ? "Условие" : "Действие", Label(kind), Kinds(line, block, test));
            if (block.HasTarget || kind == Nearby)
            {
                string value = block.CanTarget(block.Target, line.Test) ? TargetLabel(block) : "Выберите цель";
                FieldRow(kind == Nearby ? "Кто" : "Цель", value, TargetOptions(line, block, RefreshParameters));
            }
            if (kind is Patrol or AtPoint)
                FieldRow(kind == Patrol ? "От" : "Метка", PointName(block.Point), PointOptions(block, false, RefreshParameters));
            if (kind == Patrol)
                FieldRow("До", PointName(block.End), PointOptions(block, true, RefreshParameters));

            if (kind == Explore)
            {
                string[] areas = { "Вся карта", "Своя территория", "Чужая территория" };
                FieldRow("Область", areas[(int)block.Area], new (string, Action)[]
                {
                    (areas[0], () => { block.Area = ExploreArea.All; RefreshParameters(); }),
                    (areas[1], () => { block.Area = ExploreArea.Own; RefreshParameters(); }),
                    (areas[2], () => { block.Area = ExploreArea.Enemy; RefreshParameters(); })
                });
            }

            if (!Foundation && kind is (Move or Retreat or Nearby or AtPoint or Wait))
            {
                string label = kind switch
                {
                    Wait => "Секунды",
                    AtPoint or Nearby => "Радиус",
                    _ => "Дистанция"
                };
                string Value(int amount) => kind == Wait ? amount.ToString() : $"{amount} кл.";
                var values = new List<(string, Action)>();
                for (int i = kind == Move ? 0 : 1; i <= 20; i++)
                {
                    int value = i;
                    values.Add((Value(value), () => { block.Amount = value; RefreshParameters(); }));
                }
                FieldRow(label, Value(block.Amount), values.ToArray());
            }

            string help = ParameterHelp(block);
            if (help != null)
            {
                var note = ButtonAt(Form, 10, y, 238, 38, help, Color.clear, null);
                LeftText(note, 238);
                note.Caption.horizontalOverflow = HorizontalWrapMode.Wrap;
                note.Caption.color = Active;
                y += 46;
            }

            if (!Foundation) ButtonAt(Form, 10, y, test ? 116 : 70, 33, test ? "Удалить строку" : "Удалить", Item, () =>
            {
                if (test) Current.Lines.Remove(line);
                else line.Actions.Remove(block);
                Changed();
            }).Caption.resizeTextMaxSize = 13;
            var ok = ButtonAt(Form, 185, y, 63, 33, "Готово", Done, Dismiss);
            ok.Caption.color = Ink;
            ok.Caption.resizeTextMaxSize = 13;
            ReadWorkshop();
            if (workshopPlan != null && OtherForm) MarkTrainingChoice(ok);
            PlaceBelow(Form, source, 258, y + 43, 4);
        }

        private static string ParameterHelp(RuleBlock block) => block.Kind switch
        {
            AtPoint => $"Сработает, если от центра робота\nдо метки не больше {block.Amount} кл.",
            Nearby => $"Сработает, если между центрами\nроботов не больше {block.Amount} кл.",
            Move when block.Amount == 0 => block.Target == RuleTarget.Point
                ? "Робот подъедет к самой метке."
                : "Робот подъедет вплотную к цели.",
            Move => $"Робот остановится в {block.Amount} кл. от цели.\nЕсли уже ближе, останется на месте.",
            Retreat => $"Робот отъедет от цели, чтобы между\nними было не меньше {block.Amount} кл.",
            _ => null
        };

        private (string, Action)[] TargetOptions(RuleLine line, RuleBlock block, Action done)
        {
            var options = new List<(string, Action)>();
            void Choice(string label, RuleTarget value)
            {
                if (block.CanTarget(value, line.Test) && (!Foundation || TrainingTargetAllowed(value)))
                    options.Add((label, () => { block.Target = value; done(); }));
            }

            Choice("Вперёд", RuleTarget.Forward);
            Choice("Цель условия", RuleTarget.Condition);
            Choice(block.Kind == Nearby ? "Враг" : "Ближайший враг", RuleTarget.Enemy);
            Choice(block.Kind == Nearby ? "Союзник" : "Ближайший союзник", RuleTarget.Ally);
            if (block.CanTarget(RuleTarget.Point, line.Test)) options.AddRange(PointOptions(block, false, done));
            return options.ToArray();
        }
    }
}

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
            if (block.HasTarget || block.Sight && !Foundation)
            {
                string value = block.CanTarget(block.Target, line.Test, book) ? TargetLabel(block) : "Выберите объект или позицию";
                FieldRow(block.Sight ? "Кого" : "Куда", value, TargetOptions(line, block, RefreshParameters));
            }
            if (kind == AtPoint || kind == Patrol && InCourse)
                FieldRow(kind == Patrol ? "От" : "Метка", PointName(block.Point), PointOptions(block, false, RefreshParameters));
            if (kind == Patrol)
            {
                if (InCourse) FieldRow("До", PointName(block.End), PointOptions(block, true, RefreshParameters));
                else FieldRow("Путь", block.End != 0 ? Caption(block) : block.Point == 0 ? "Задайте путь" : PointName(block.Point),
                    PathOptions(block, RefreshParameters));
                FieldRow("Режим", block.WholePath ? "Весь сразу" : "Пока условие", new (string, Action)[]
                {
                    ("Пока условие", () => { block.WholePath = false; RefreshParameters(); }),
                    ("Весь сразу", () => { block.WholePath = true; RefreshParameters(); })
                });
            }
            if (kind is Signal or SendSignal)
            {
                SignalRow(block, y, RefreshParameters);
                y += 41;
                if (kind == SendSignal)
                {
                    FieldRow("Режим", ModeNames[(int)block.Mode], Choices(ModeNames,
                        i => { block.Mode = (SignalMode)i; RefreshParameters(); }));
                    if (block.Mode != SignalMode.Off)
                    {
                        FieldRow("Данные", block.SendsData ? DataLabel(block) : "+ Информация",
                            TargetOptions(line, block, RefreshParameters));
                    }
                }
            }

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

            if (!Foundation && (block.Sight || kind is Move or Retreat or AtPoint or Wait ||
                kind == SendSignal && block.Mode == SignalMode.Timed))
            {
                string label = kind switch
                {
                    Wait or SendSignal => "Секунды",
                    AtPoint or Enemy or Nearby => "Радиус",
                    _ => "Дистанция"
                };
                string Value(int amount) => kind is Wait or SendSignal ? amount.ToString()
                    : block.Sight && amount == 0 ? "Без ограничения" : $"{amount} кл.";
                var values = new List<(string, Action)>();
                for (int i = kind == Move || block.Sight ? 0 : 1; i <= 20; i++)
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

            if (!Foundation) ButtonAt(Form, 10, y, test ? 116 : 70, 33, test ? "Удалить строку" : "Удалить", Error, () =>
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
            AtPoint => $"Сработает, если до объекта или\nпозиции не больше {block.Amount} кл.",
            Enemy or Nearby => "В прямой видимости в пределах\nуказанного радиуса.",
            Patrol => block.WholePath ? "Сначала доедет до конца пути,\nпотом проверит условия."
                : "При смене строки запомнит,\nк какой вершине ехал.",
            Stop => "Остановится до назначения\nновой программы.",
            Signal => "Сработает, пока у команды\nвключён сигнал этого цвета.",
            Move when block.Amount == 0 => "Подъедет к позиции или\nвплотную к объекту.",
            Move => $"Остановится за {block.Amount} кл. до объекта\nили позиции.",
            Retreat => $"Отъедет от объекта или позиции\nминимум на {block.Amount} кл.",
            _ => null
        };

        private (string, Action)[] TargetOptions(RuleLine line, RuleBlock block, Action done)
        {
            var options = new List<(string, Action)>();
            void Choice(string label, RuleTarget value)
            {
                if (block.CanTarget(value, line.Test, book) && (!Foundation || TrainingTargetAllowed(value)))
                    options.Add((label, () => { block.Target = value; block.Point = 0; done(); }));
            }

            if (block.Kind == SendSignal)
                options.Add(("Без данных", () => { block.Point = 0; block.Target = default; done(); }));
            Choice("Вперёд", RuleTarget.Forward);
            Choice("Объект условия", RuleTarget.Condition);
            Choice("Позиция условия", RuleTarget.ConditionPosition);
            Choice("Цель из сигнала", RuleTarget.Signal);
            Choice("Любой робот", RuleTarget.Any);
            Choice(block.Sight ? "Чужой робот" : "Ближайший враг", RuleTarget.Enemy);
            Choice(block.Sight ? "Свой робот" : "Ближайший союзник", RuleTarget.Ally);
            if (block.CanTarget(RuleTarget.Point, line.Test, book)) options.AddRange(PointOptions(block, false, done));
            return options.ToArray();
        }
    }
}

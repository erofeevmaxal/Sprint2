using System;
using System.Collections.Generic;
using UnityEngine;
using static Sprint2.Programming.Rules.BlockKind;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private static string TargetField(BlockKind? kind) => kind switch
        {
            Move => "Направление",
            Retreat => "Откуда",
            _ => "Куда"
        };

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
                ActionEdited(block);
                Parameters(tiles[block].Rect, line, block, test);
            }

            void FieldRow(string label, string value, (string, Action)[] options, bool missing = false)
            {
                var title = ButtonAt(Form, 10, y, 74, 33, label, Color.clear, null);
                LeftText(title, 74);

                RuleButton field = null;
                field = ButtonAt(Form, 88, y, 160, 33, value, missing ? Error : Field,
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
            if (kind == Paint)
                FieldRow("Краска", PaintStates[(int)block.Paint], Choices(PaintStates, i =>
                {
                    block.Paint = (PaintTest)i;
                    RefreshParameters();
                }));
            if (kind == Move && !Foundation && !InCourse)
            {
                string mode = block.ForwardMove ? "Вперёд" : block.PathMove ? "По пути" :
                    block.FreeNearby ? "Свободное место рядом" : "К позиции или объекту";
                FieldRow("Направление", mode, MovementModes(block, RefreshParameters));
                if (!block.ForwardMove && !block.PathMove)
                    FieldRow(block.FreeNearby ? "Вокруг" : "Куда", TargetLabel(line, block),
                        TargetOptions(line, block, RefreshParameters, block.FreeNearby), !line.ValidAction(block, book));
            }
            else if (block.HasTarget || block.Sight && !Foundation || block.RobotFilter)
            {
                string value = line.Allows(block, block.Target, book) ? TargetLabel(line, block) : "Выберите объект или позицию";
                string field = block.RobotFilter ? "Кто" : block.Sight ? "Кого" : TargetField(kind);
                FieldRow(field, block.FreeNearby ? "Свободное место рядом" : value,
                    TargetOptions(line, block, RefreshParameters),
                    !block.FreeNearby && !block.PathMove && block.NeedsPoint && book.Find(block.Point) == null);
                if (block.FreeNearby)
                    FieldRow("Вокруг", value, TargetOptions(line, block, RefreshParameters, true),
                        block.NeedsPoint && book.Find(block.Point) == null);
            }
            if (block.DirectionTurn)
            {
                FieldRow("Режим", TurnModes[block.RelativeTurn ? 1 : 0], Choices(TurnModes, i =>
                {
                    block.RelativeTurn = i == 1;
                    RefreshParameters();
                }));
                DirectionRow(block, y, RefreshParameters);
                y += 41;
            }
            if (kind == Shoot && !Foundation)
                FieldRow("Режим", ShootModes[block.OnlyIfEnoughPaint ? 1 : 0], Choices(ShootModes, i =>
                {
                    block.OnlyIfEnoughPaint = i == 1;
                    RefreshParameters();
                }));
            if (kind == AtPoint)
                FieldRow("Метка", PointName(block.Point), PointOptions(block, false, RefreshParameters));
            if (block.PathMove)
            {
                if (InCourse)
                {
                    FieldRow("От", PointName(block.Point), PointOptions(block, false, RefreshParameters, pathStart: true), book.Find(block.Point) == null);
                    FieldRow("До", PointName(block.End), PointOptions(block, true, RefreshParameters), book.Find(block.End) == null);
                }
                else
                {
                    string path = block.End != 0 ? Caption(line, block) : block.Point == 0 ? "Задайте путь" : PointName(block.Point);
                    FieldRow("Путь", path, PathOptions(block, RefreshParameters), !line.ValidAction(block, book));
                }
            }
            if (!Foundation && kind == Move && !block.ForwardMove && !block.FreeNearby)
                FieldRow("Способ", block.Direct ? "Напролом" : "Искать путь", new (string, Action)[]
                {
                    ("Искать путь", () => { block.Direct = false; RefreshParameters(); }),
                    ("Напролом", () => { block.Direct = true; RefreshParameters(); })
                });
            if (!Foundation && kind is (Move or Retreat or Explore))
                FieldRow("Режим", block.WholePath ? "Весь путь сразу" : "Пока условие", new (string, Action)[]
                {
                    ("Пока условие", () => { block.WholePath = false; RefreshParameters(); }),
                    ("Весь путь сразу", () => { block.WholePath = true; RefreshParameters(); })
                });
            if (kind is Signal or SendSignal)
            {
                SignalRow(block, y, RefreshParameters);
                y += 41;
                if (kind == Signal)
                {
                    int state = block.SignalSwitched ? 2 : block.SignalOff ? 1 : 0;
                    FieldRow("Состояние", SignalStates[state], Choices(SignalStates, i =>
                    {
                        block.Mode = i switch { 1 => SignalMode.Off, 2 => SignalMode.Switched, _ => SignalMode.On };
                        RefreshParameters();
                    }));
                }
                else
                {
                    FieldRow("Режим", ModeNames[(int)block.Mode], Choices(ModeNames,
                        i => { block.Mode = (SignalMode)i; RefreshParameters(); }));
                    if (block.Mode != SignalMode.Off)
                    {
                        FieldRow("Данные", block.SendsData ? DataLabel(line, block) : "Без данных",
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

            if (kind == Zone)
                FieldRow("Зона", block.OwnZone ? "Моя" : "Чужая", new (string, Action)[]
                {
                    ("Моя", () => { block.OwnZone = true; RefreshParameters(); }),
                    ("Чужая", () => { block.OwnZone = false; RefreshParameters(); })
                });

            if (kind == Health)
            {
                FieldRow("Здоровье", block.AboveHealth ? "Больше" : "Меньше", new (string, Action)[]
                {
                    ("Меньше", () => { block.AboveHealth = false; RefreshParameters(); }),
                    ("Больше", () => { block.AboveHealth = true; RefreshParameters(); })
                });
                FieldRow("Доля", HealthLevels[block.HealthSixths - 1], Choices(HealthLevels, i =>
                {
                    block.HealthSixths = i + 1;
                    RefreshParameters();
                }));
            }

            bool moveAmount = kind == Move && !block.PathMove && (!block.ForwardMove || block.WholePath);
            if (!Foundation && block.Target != RuleTarget.Self && (block.Sight || block.RobotFilter || moveAmount || kind is Retreat or AtPoint or Wait ||
                kind == SendSignal && block.Mode == SignalMode.Timed))
            {
                if (block.Sight)
                    FieldRow("Дистанция", block.MinimumDistance ? "Не меньше чем" : "Не более чем", new (string, Action)[]
                    {
                        ("Не более чем", () => { block.MinimumDistance = false; RefreshParameters(); }),
                        ("Не меньше чем", () => { block.MinimumDistance = true; RefreshParameters(); })
                    });

                string label = kind switch
                {
                    Move when block.ForwardMove => "Секунды",
                    Wait or SendSignal => "Секунды",
                    Damaged or Died or Health => "Где",
                    AtPoint or Enemy or Nearby => "Радиус",
                    _ => "Дистанция"
                };
                string Value(int amount) => block.ForwardMove || kind is Wait or SendSignal ? amount.ToString()
                    : block.RobotFilter ? amount == 0 ? "Где угодно" : $"В радиусе {amount} кл."
                    : block.Sight && amount == 0 ? "Без ограничения" : $"{amount} кл.";
                var values = new List<(string, Action)>();
                int minimum = kind == Move && !block.ForwardMove && !block.FreeNearby || block.Sight || block.RobotFilter ? 0 : 1;
                for (int i = minimum; i <= 20; i++)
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

            string delete = test ? line.Paired ? "Удалить условие" : "Удалить строку" : "Удалить";
            if (!Foundation) ButtonAt(Form, 10, y, test ? 142 : 70, 33, delete, Error, () =>
            {
                if (!test) line.Actions.Remove(block);
                else if (!line.Paired) Current.Lines.Remove(line);
                else
                {
                    if (block == line.Test) line.Test = line.Second;
                    line.Second = new RuleBlock();
                }
                Changed();
            }).Caption.resizeTextMaxSize = 13;
            var ok = ButtonAt(Form, 185, y, 63, 33, "Готово", Done, Dismiss);
            ok.Caption.color = Ink;
            ok.Caption.resizeTextMaxSize = 13;
            ReadWorkshop();
            if (workshopPlan != null && OtherForm) MarkTrainingChoice(ok);
            PlaceBelow(Form, source, 258, y + 43, 4);
        }

        private static readonly string[] ShootModes =
            { "Дождаться перезарядки", "Если достаточно краски" };

        private static readonly string[] PaintStates =
            { "Закончилась", "Полный запас", "Ниже половины", "Больше половины" };

        private static string ParameterHelp(RuleBlock block) => block.Kind switch
        {
            AtPoint => $"Сработает, если до объекта или\nпозиции не больше {block.Amount} кл.",
            Enemy or Nearby when block.Amount == 0 => "В прямой видимости на любом\nрасстоянии.",
            Enemy or Nearby => block.MinimumDistance ? "В прямой видимости не ближе\nуказанного расстояния."
                : "В прямой видимости не дальше\nуказанного расстояния.",
            Shoot when block.Target == RuleTarget.Enemy => "Стреляет по ближайшему врагу\nв прямой видимости.",
            Move when block.FreeNearby => "Ищет свободное место на заданном\nрасстоянии от центра цели.",
            Move when block.Direct && !block.ForwardMove => "Едет прямо к цели, даже если\nдорогу перекрывает стена.",
            Move when block.PathMove => block.WholePath ? "Сначала доедет до конца пути,\nпотом проверит условия."
                : "При смене строки запомнит,\nк какой вершине ехал.",
            Stop => "Остановится до назначения\nновой программы.",
            Signal when block.SignalSwitched => "При включении, выключении\nили на каждый импульс.",
            Signal when block.SignalOff => "Сработает, если сигнал выключен\nи нет нового импульса.",
            Signal => "Сработает при включённом сигнале\nили получении импульса.",
            SendSignal when block.Mode == SignalMode.Pulse => "Пока робот обрабатывает импульс,\nповторы этого цвета пропускаются.",
            Move when block.ForwardMove && !block.WholePath => "Едет вперёд, пока эта строка\nсрабатывает первой.",
            Move when block.ForwardMove => "Поедет прямо в направлении,\nкуда повёрнут робот.",
            Move when block.Amount == 0 => "Подъедет к позиции или\nвплотную к объекту.",
            Move => $"Остановится за {block.Amount} кл. до объекта\nили позиции.",
            Retreat => $"Отъедет от объекта или позиции\nминимум на {block.Amount} кл.",
            _ => null
        };

        private static readonly string[] HealthLevels = { "1/6", "1/3", "1/2", "2/3", "5/6", "100%" };

        private (string, Action)[] TargetOptions(RuleLine line, RuleBlock block, Action done, bool anchor = false)
        {
            var options = new List<(string, Action)>();
            void Selected()
            {
                block.FreeNearby = anchor;
                if (block.Kind == Health && block.Target == RuleTarget.Self) block.Amount = 0;
                if (block.OwnDeath)
                {
                    block.Amount = 0;
                    line.Actions.RemoveAll(a => a.Kind != SendSignal);
                }
                done();
            }

            void Choice(string label, RuleTarget value)
            {
                if (line.Allows(block, value, book) && (!Foundation || TrainingTargetAllowed(value)))
                    options.Add((label, () => { block.SetTarget(value); Selected(); }));
            }

            if (block.Kind == SendSignal)
                options.Add(("Без данных", () => { block.Point = 0; block.Target = default; done(); }));
            Choice(DirectionLabel, RuleTarget.Direction);
            Choice("Я", RuleTarget.Self);
            Choice(line.Predicate.OwnDeath ? "Где я умер" : "Моя позиция", RuleTarget.SelfPosition);
            Choice(ConditionName(line.Predicate), RuleTarget.Condition);
            Choice("Позиция условия", RuleTarget.ConditionPosition);
            Choice("Цель из сигнала", RuleTarget.Signal);
            if (block.Kind != Move || Foundation || InCourse) Choice("Вперёд", RuleTarget.Forward);
            if (block.Kind == Move && InCourse && CourseChoice(Patrol))
                options.Add(("По пути", () =>
                {
                    if (!block.PathMove)
                    {
                        var first = book.DefaultMarker;
                        block.SetTarget(RuleTarget.Path, first?.Id ?? 0);
                    }
                    Selected();
                }));
            Choice(block.RobotFilter ? "Любой" : "Любой робот", RuleTarget.Any);
            Choice(block.RobotFilter ? "Чужой" : block.Sight ? "Чужой робот" : "Ближайший враг", RuleTarget.Enemy);
            Choice(block.Kind == Health ? "Союзник" : block.RobotFilter ? "Свой" : block.Sight ? "Свой робот" : "Ближайший союзник", RuleTarget.Ally);
            if (line.Allows(block, RuleTarget.Point, book)) options.AddRange(PointOptions(block, false, Selected));
            return options.ToArray();
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using Sprint2.Training;
using static Sprint2.Programming.Rules.BlockKind;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        internal static string Label(BlockKind kind) => kind switch
        {
            Enemy or Nearby => "Вижу", Signal => "Сигнал", SendSignal => "Дать сигнал",
            Damaged => "Получил урон", Died => "Робот умер",
            Paint => "Запас краски", Health => "Здоровье",
            AtPoint => "У метки", Always => "Всегда", Move => "Ехать", Retreat => "Отступать",
            Zone => "Зона", Explore => "Исследовать", Stop => "Стоп",
            Turn => "Повернуться",
            Shoot => "Стрелять", Wait => "Ждать", _ => "Заменить блок"
        };

        private string Mark(int id) => book.Find(id)?.Name ?? "?";

        private static string ConditionName(RuleBlock test) => test.Kind switch
        {
            Damaged => "Получивший урон",
            Health => "Робот из условия",
            Enemy or Nearby => "Увиденный",
            _ => "Объект условия"
        };

        private string TargetLabel(RuleLine line, RuleBlock block, bool compact = false) => block.Target switch
        {
            RuleTarget.Self => "Я",
            RuleTarget.SelfPosition => line.Predicate.OwnDeath ? "Где я умер" : "Моя позиция",
            RuleTarget.Forward => "Вперёд",
            RuleTarget.Direction => compact ? (block.RelativeTurn ? "Робот" : "Карта") : DirectionLabel,
            RuleTarget.Path => "По пути",
            RuleTarget.Point => compact ? Mark(block.Point) : PointName(block.Point),
            RuleTarget.Enemy => block.RobotFilter ? "Чужой" : compact ? "Враг" : block.Sight ? "Чужой робот" : "Ближайший враг",
            RuleTarget.Ally when block.Kind == Health => "Союзник",
            RuleTarget.Ally => compact || block.RobotFilter ? "Свой" : block.Sight ? "Свой робот" : "Ближайший союзник",
            RuleTarget.Any => compact || block.RobotFilter ? "Любой" : "Любой робот",
            RuleTarget.Signal => compact ? "Сигнал" : "Цель из сигнала",
            RuleTarget.ConditionPosition => compact ? "Позиц." : "Позиция условия",
            RuleTarget.Condition => compact && line.Predicate.Kind == Damaged ? "Ранен" : ConditionName(line.Predicate),
            _ => compact ? "?" : "Выберите объект или позицию"
        };

        private string DataLabel(RuleLine line, RuleBlock block) => block.Point != 0 ? PointName(block.Point) : TargetLabel(line, block);

        private string Caption(RuleLine line, RuleBlock block) => block.Kind switch
        {
            Health => TargetLabel(line, block, true) + (block.Amount > 0 ? $" ≤{block.Amount}" : "")
                + (block.AboveHealth ? "\n>" : "\n<") + HealthLevels[block.HealthSixths - 1],
            Damaged or Died => TargetLabel(line, block, true),
            Enemy or Nearby => TargetLabel(line, block, true) + (block.Amount > 0 ? (block.MinimumDistance ? " ≥" : " ≤") + block.Amount : ""),
            Signal => block.SignalSwitched ? "Перекл." : block.SignalOff ? "Выкл" : "Горит",
            Paint => block.Paint switch
            {
                PaintTest.Full => "100%",
                PaintTest.BelowHalf => "< 50%",
                PaintTest.AboveHalf => "> 50%",
                _ => "0%"
            },
            SendSignal => block.Mode == SignalMode.Pulse ? "Имп." : block.Mode == SignalMode.Timed ? block.Amount + " с" : block.Mode == SignalMode.On ? "Вкл" : "Выкл",
            AtPoint => Mark(block.Point), Always => "Всегда",
            Move when block.PathMove => block.End == 0 ? Mark(block.Point) : Mark(block.Point) + "–" + Mark(block.End),
            Move when block.FreeNearby => "≈" + TargetLabel(line, block, true) + " " + block.Amount,
            Move when block.ForwardMove => block.WholePath ? "↑ " + block.Amount + " с" : "Вперёд",
            Wait => block.Amount + " с", Stop => "Стоп",
            Explore => block.Area == ExploreArea.All ? "Карта" : block.Area == ExploreArea.Own ? "Своя" : "Чужая",
            Zone => block.OwnZone ? "Моя" : "Чужая",
            _ => TargetLabel(line, block, true)
        };

        private void DrawTile(RuleLine line, RuleBlock block, bool test, float x, float y)
        {
            bool empty = block.Kind == Empty;
            bool supported = block.Supported(test);
            bool valid = test ? block.Valid(book, null) : line.ValidAction(block, book);
            var color = test ? Blue : Teal;
            if (!valid) color = empty ? Plus : Error;
            RuleButton tile = null;
            tile = ButtonAt(Rows, x, y, Tile, Tile, empty ? "" : supported ? Caption(line, block) : "?", color, () =>
            {
                if (empty) Choose(tile.Rect, line, block, test);
                else Parameters(tile.Rect, line, block, test);
            }, empty ? "Add" : block.PathMove ? "Patrol" : supported ? block.Kind.ToString() : null);
            if (supported)
            {
                if (block.Kind is Signal or SendSignal) tile.Icon.color = SignalColors[(int)block.Signal];
                if (block.DirectionTurn) ShowArrow(tile, block.Direction);
                tile.Icon.rectTransform.anchoredPosition = new Vector2(0, 8);
                tile.Caption.rectTransform.sizeDelta = new Vector2(44, 17);
                tile.Caption.rectTransform.anchoredPosition = new Vector2(0, -12);
                tile.Caption.fontSize = 12;
                if (block.Kind == Health)
                {
                    tile.Icon.rectTransform.sizeDelta = new Vector2(14, 14);
                    tile.Icon.rectTransform.anchoredPosition = new Vector2(0, 14);
                    tile.Caption.rectTransform.sizeDelta = new Vector2(44, 27);
                    tile.Caption.rectTransform.anchoredPosition = new Vector2(0, -7);
                    tile.Caption.resizeTextMaxSize = 10;
                }
                if (valid && block.NeedsPoint) tile.Caption.color = Gold;
            }
            if (FocusRowButton(Current.Lines.IndexOf(line), test ? -1 : line.Actions.IndexOf(block), WorkshopPart.Kind))
                MarkWorkshopButton(tile);
            tile.interactable = TrainingEditable(line);
            tiles[block] = tile;
            tile.Press = screen => BeginReorder(tile, line, test ? null : block, screen);
        }

        private RuleButton AddTile(float x, float y, Action<RectTransform> click)
        {
            RuleButton plus = null;
            plus = ButtonAt(Rows, x, y, Tile, Tile, "", Plus, () => click(plus.Rect), "Add");
            return plus;
        }

        private void AddAction(RuleLine line, float x, float y)
        {
            var plus = AddTile(x, y, source => Choose(source, line, null, false));
            if (FocusRowButton(Current.Lines.IndexOf(line), line.Actions.Count, WorkshopPart.Kind)) MarkWorkshopButton(plus);
            actionEnds[line] = plus.Rect;
            plus.interactable = TrainingEditable(line);
        }

        private void Choose(RectTransform source, RuleLine line, RuleBlock previous, bool test)
        {
            var options = Kinds(line, previous, test);
            if (!test && line.Predicate.OwnDeath && options.Length == 1) options[0].Item2();
            else Menu(source, options);
        }

        private (string, Action)[] Kinds(RuleLine line, RuleBlock previous, bool test)
        {
            var items = new List<(string, Action)>();
            foreach (var kind in test ? RuleBlock.Tests : RuleBlock.Actions)
            {
                if (!TrainingChoice(kind, test)) continue;
                if (!test && line.Predicate.OwnDeath && kind != SendSignal) continue;
                if (test && (line.Paired || previous == line.Second))
                {
                    var other = previous == line.Test ? line.Second : line.Test;
                    if ((kind == Signal) == (other.Kind == Signal)) continue;
                }
                items.Add((Label(kind), () =>
                {
                    if (previous?.Kind == kind) return;
                    var next = new RuleBlock(kind, test ? null : line.Predicate, book);
                    if (next.Target == RuleTarget.Condition && !line.Allows(next, next.Target, book))
                        next.Target = RuleTarget.ConditionPosition;
                    if (test && previous == line.Second) line.Second = next;
                    else if (test) line.Test = next;
                    else if (previous == null) line.Actions.Add(next);
                    else line.Actions[line.Actions.IndexOf(previous)] = next;

                    Changed();
                    ActionEdited(next);
                    BlockPlaced?.Invoke();
                    if (previous?.Kind is not (null or Empty) || kind is not (Always or Stop) && !(Foundation && kind == Enemy))
                        Parameters(tiles[next].Rect, line, next, test);
                }));
            }
            return items.ToArray();
        }

        private readonly Dictionary<RuleBlock, RuleButton> tiles = new();
    }
}

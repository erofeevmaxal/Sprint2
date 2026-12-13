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
            Enemy => "Вижу врага", Nearby => "Робот рядом",
            AtPoint => "У метки", Always => "Всегда", Move => "Ехать к", Retreat => "Отступать от",
            Patrol => "Патрулировать", Explore => "Исследовать", Stop => "Остановиться",
            Shoot => "Стрелять", Wait => "Ждать", _ => "Заменить блок"
        };

        private string Mark(int id) => book.Find(id)?.Name ?? "?";

        private string TargetLabel(RuleBlock block, bool compact = false) => block.Target switch
        {
            RuleTarget.Forward => "Вперёд",
            RuleTarget.Point => compact ? Mark(block.Point) : PointName(block.Point),
            RuleTarget.Enemy => compact || block.Kind == Nearby ? "Враг" : "Ближайший враг",
            RuleTarget.Ally => compact ? "Свой" : block.Kind == Nearby ? "Союзник" : "Ближайший союзник",
            RuleTarget.Condition => compact ? "Цель" : "Цель условия",
            _ => compact ? "?" : "Выберите цель"
        };

        private string Caption(RuleBlock block) => block.Kind switch
        {
            Enemy => "Враг", Nearby => TargetLabel(block, true) + " " + block.Amount,
            AtPoint => Mark(block.Point), Always => "Всегда", Patrol => Mark(block.Point) + "–" + Mark(block.End),
            Wait => block.Amount + " с", Stop => "Стоп",
            Explore => block.Area == ExploreArea.All ? "Карта" : block.Area == ExploreArea.Own ? "Своя" : "Чужая",
            _ => TargetLabel(block, true)
        };

        private string Description(RuleBlock block)
        {
            string label = Label(block.Kind);
            if (block.HasTarget || block.Kind == Nearby) label += " · " + TargetLabel(block);
            if (block.Kind is AtPoint or Patrol or Explore or Wait) label += " · " + Caption(block);
            if (block.Kind is Nearby or AtPoint) label += $" · радиус {block.Amount} кл.";
            if (block.Kind is Move or Retreat) label += $" · дистанция {block.Amount} кл.";
            return label;
        }

        private void DrawTile(RuleLine line, RuleBlock block, bool test, float x, float y)
        {
            bool empty = block.Kind == Empty;
            bool supported = block.Supported(test);
            bool valid = block.Valid(book, test ? null : line.Test);
            var color = empty ? Plus : !valid ? Error : test ? Blue : Teal;
            RuleButton tile = null;
            tile = ButtonAt(Rows, x, y, Tile, Tile, empty ? "" : supported ? Caption(block) : "?", color, () =>
            {
                if (empty) Choose(tile.Rect, line, block, test);
                else Parameters(tile.Rect, line, block, test);
            }, empty ? "Add" : supported ? block.Kind.ToString() : null);
            if (supported)
            {
                tile.Icon.rectTransform.anchoredPosition = new Vector2(0, 8);
                tile.Caption.rectTransform.sizeDelta = new Vector2(44, 17);
                tile.Caption.rectTransform.anchoredPosition = new Vector2(0, -12);
                tile.Caption.fontSize = 12;
                if (valid && block.NeedsPoint) tile.Caption.color = Gold;
            }
            if (FocusRowButton(Current.Lines.IndexOf(line), test ? -1 : line.Actions.IndexOf(block), WorkshopPart.Kind))
                MarkWorkshopButton(tile);
            tile.interactable = TrainingEditable(line);
            tiles[block] = tile;
            tile.Press = screen => BeginReorder(tile, line, test ? null : block, screen);
            Tooltip(tile, () => empty ? "Выбрать условие" : !supported ? "Замените или удалите устаревший блок"
                : !valid ? "Выберите цель или метку" : Description(block));
        }

        private void AddAction(RuleLine line, float x, float y)
        {
            RuleButton plus = null;
            plus = ButtonAt(Rows, x, y, Tile, Tile, "", Plus, () => Choose(plus.Rect, line, null, false), "Add");
            if (FocusRowButton(Current.Lines.IndexOf(line), line.Actions.Count, WorkshopPart.Kind)) MarkWorkshopButton(plus);
            plus.interactable = TrainingEditable(line);
            Tooltip(plus, () => "Добавить действие");
        }

        private void Choose(RectTransform source, RuleLine line, RuleBlock previous, bool test)
        {
            Menu(source, Kinds(line, previous, test));
        }

        private (string, Action)[] Kinds(RuleLine line, RuleBlock previous, bool test)
        {
            var items = new List<(string, Action)>();
            foreach (var kind in test ? RuleBlock.Tests : RuleBlock.Actions)
            {
                if (!TrainingChoice(kind, test)) continue;
                items.Add((Label(kind), () =>
                {
                    if (previous?.Kind == kind) return;
                    var next = new RuleBlock(kind, test ? null : line.Test);
                    if (test) line.Test = next;
                    else if (previous == null) line.Actions.Add(next);
                    else line.Actions[line.Actions.IndexOf(previous)] = next;

                    Changed();
                    BlockPlaced?.Invoke();
                    if (previous?.Kind is not (null or Empty) || kind is not (Always or Enemy or Stop))
                        Parameters(tiles[next].Rect, line, next, test);
                }));
            }
            return items.ToArray();
        }

        private readonly Dictionary<RuleBlock, RuleButton> tiles = new();
    }
}

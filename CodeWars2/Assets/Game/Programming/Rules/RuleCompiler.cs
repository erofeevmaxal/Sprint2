using System;
using System.Collections.Generic;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;

namespace Sprint2.Programming.Rules
{
    internal sealed class ChooseLine : Command
    {
        internal readonly RuleBook Book;
        internal readonly List<Waypoint> References = new();
        internal readonly Dictionary<int, Waypoint> DeathWatches = new();
        internal readonly List<(RuleLine Line, SequenceCommand Body)> Lines = new();

        internal ChooseLine(RuleBook book) : base("rules") => Book = book;
    }

    internal sealed class RuleAction : Command
    {
        internal readonly RuleBlock Block;
        internal readonly RuleBook Book;

        internal readonly BlockKind SourceKind;

        internal RuleAction(string id, RuleBlock block, RuleBook book, BlockKind? sourceKind = null) : base(id)
        {
            Block = block;
            SourceKind = sourceKind ?? block.Kind;
            Book = book;
        }
    }

    public static class RuleCompiler
    {
        // Commands are a snapshot. All deployed copies still follow the same movable markers.
        public static RobotProgram Compile(RuleProgram draft, RuleBook book)
        {
            var error = draft.Error(book);
            if (error != null) throw new InvalidOperationException(error);

            var choose = new ChooseLine(book);
            foreach (var line in draft.Copy().Lines)
            {
                string row = $"line-{choose.Lines.Count}";
                var commands = new List<Command>();
                foreach (var block in line.Actions)
                {
                    string id = $"{row}-{commands.Count}";
                    if (block.Kind == BlockKind.Wait)
                        commands.Add(new WaitCommand(id, block.Amount));
                    else if (block.DirectionTurn)
                        commands.Add(new TurnCommand(id, block.TurnDegrees, absolute: !block.RelativeTurn));
                    else commands.Add(new RuleAction(id, block, book));
                }
                choose.Lines.Add((line, new SequenceCommand(row, commands)));
            }

            foreach (var point in book.Points)
            {
                bool Used(RuleBlock block) => block.Uses(point.Id) ||
                    block.PathMove && book.Find(block.Point)?.Vertices?.Exists(v => v.Marker == point.Id) == true;
                bool required = false;
                foreach (var (line, _) in choose.Lines)
                {
                    if (line.Predicate.Kind == BlockKind.Died && line.Predicate.Uses(point.Id))
                        choose.DeathWatches[point.Id] = point;
                    else if (Used(line.Predicate)) required = true;

                    if (line.Actions.Exists(Used)) required = true;
                }
                if (required) choose.References.Add(point);
            }

            var state = new ProgramState("rules", "rules", new SequenceCommand("rules", new List<Command> { choose }));
            return new RobotProgram(new Dictionary<string, ProgramState> { { state.Name, state } }, state.Name, state.Name)
                { Version = draft.Version };
        }
    }
}

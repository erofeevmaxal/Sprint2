using System;
using System.Collections.Generic;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;

namespace Sprint2.Programming.Rules
{
    internal sealed class ChooseLine : Command
    {
        internal readonly RuleBook Book;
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
                    else if (block.Kind == BlockKind.Patrol)
                    {
                        foreach (int point in new[] { block.Point, block.End })
                            commands.Add(new RuleAction($"{row}-{commands.Count}", new RuleBlock(BlockKind.Move)
                                { Target = RuleTarget.Point, Point = point }, book, BlockKind.Patrol));
                    }
                    else commands.Add(new RuleAction(id, block, book));
                }
                choose.Lines.Add((line, new SequenceCommand(row, commands)));
            }

            var state = new ProgramState("rules", "rules", new SequenceCommand("rules", new List<Command> { choose }));
            return new RobotProgram(new Dictionary<string, ProgramState> { { state.Name, state } }, state.Name, state.Name);
        }
    }
}

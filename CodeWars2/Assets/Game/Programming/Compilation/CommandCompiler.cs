using System.Collections.Generic;
using System.Xml.Linq;
using Sprint2.Programming.Model.Commands;

namespace Sprint2.Programming.Compilation
{
    internal sealed class CommandCompiler
    {
        private readonly HashSet<string> stateNames;

        public CommandCompiler(HashSet<string> stateNames)
        {
            this.stateNames = stateNames;
        }

        public SequenceCommand Sequence(XElement owner, XElement first)
        {
            var commands = new List<Command>();

            for (var block = first; block != null; block = BlockXml.Connection(block, "next"))
            {
                if (BlockXml.IsEnabled(block))
                    commands.Add(Compile(block));
            }

            return new SequenceCommand(BlockXml.Id(owner), commands);
        }

        private Command Compile(XElement block)
        {
            string id = BlockXml.Id(block);

            switch (BlockXml.Type(block))
            {
                case "unit_move_seconds":
                    return new MoveCommand(id, MoveLimit.Seconds, BlockXml.Number(block, "SECONDS", true));

                case "unit_move_distance":
                    return new MoveCommand(id, MoveLimit.DistanceOrCollision, BlockXml.Number(block, "DISTANCE", true));

                case "unit_turn":
                    return new TurnCommand(id, BlockXml.Number(block, "DEGREES", false));

                case "unit_repeat":
                    return new RepeatCommand(id, BlockXml.Integer(block, "COUNT", 1, 64),
                        Sequence(block, BlockXml.Connection(block, "statement", "BODY")));

                case "unit_if":
                    return new IfCommand(id, ExpressionCompiler.Boolean(BlockXml.Value(block, "CONDITION")),
                        Sequence(block, BlockXml.Connection(block, "statement", "BODY")),
                        Sequence(block, BlockXml.Connection(block, "statement", "ELSE")));

                case "unit_change_state":
                    string target = BlockXml.Field(block, "STATE");
                    if (!stateNames.Contains(target))
                        throw new BlockCompilationException(block, $"Состояние «{target}» не найдено.");

                    return new ChangeStateCommand(id, target);

                default:
                    throw new BlockCompilationException(block, $"Блок «{BlockXml.Type(block)}» пока не поддерживается компилятором.");
            }
        }
    }
}

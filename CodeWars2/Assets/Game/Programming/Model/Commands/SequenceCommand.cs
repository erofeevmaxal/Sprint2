using System.Collections.Generic;

namespace Sprint2.Programming.Model.Commands
{
    public sealed class SequenceCommand : Command
    {
        public IReadOnlyList<Command> Commands { get; }

        public SequenceCommand(string sourceBlockId, List<Command> commands) : base(sourceBlockId)
        {
            Commands = commands.AsReadOnly();
        }
    }
}

using System.Collections.Generic;

namespace Sprint2.Programming.Model.Commands
{
    public sealed class SwitchCommand : Command
    {
        public ProgramNode Value { get; }
        public IReadOnlyList<Case> Cases { get; }
        public SequenceCommand Default { get; }

        public SwitchCommand(string source, ProgramNode value, IReadOnlyList<Case> cases, SequenceCommand fallback) : base(source)
        {
            Value = value;
            Cases = cases;
            Default = fallback;
        }

        public readonly struct Case
        {
            public readonly ProgramNode Value;
            public readonly SequenceCommand Body;

            public Case(ProgramNode value, SequenceCommand body)
            {
                Value = value;
                Body = body;
            }
        }
    }
}

using Sprint2.Programming.Model.Commands;

namespace Sprint2.Programming.Model
{
    public sealed class ProgramState : ProgramNode
    {
        public string Name { get; }
        public SequenceCommand Body { get; }

        public ProgramState(string sourceBlockId, string name, SequenceCommand body) : base(sourceBlockId)
        {
            Name = name;
            Body = body;
        }
    }
}

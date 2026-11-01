namespace Sprint2.Programming.Model.Commands
{
    public sealed class RepeatCommand : Command
    {
        public int Count { get; }
        public SequenceCommand Body { get; }

        public RepeatCommand(string sourceBlockId, int count, SequenceCommand body) : base(sourceBlockId)
        {
            Count = count;
            Body = body;
        }
    }
}

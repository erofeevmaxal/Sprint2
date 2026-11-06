namespace Sprint2.Programming.Model.Commands
{
    public sealed class TakePaintCommand : Command
    {
        public TakePaintCommand(string sourceBlockId) : base(sourceBlockId) { }
    }
}

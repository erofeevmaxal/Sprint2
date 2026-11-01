namespace Sprint2.Programming.Model.Commands
{
    public abstract class Command : ProgramNode
    {
        protected Command(string sourceBlockId) : base(sourceBlockId) { }
    }
}

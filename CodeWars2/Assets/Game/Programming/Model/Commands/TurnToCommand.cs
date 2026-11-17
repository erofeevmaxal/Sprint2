using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    public sealed class TurnToCommand : Command
    {
        public ProgramNode Target { get; }

        public TurnToCommand(string sourceBlockId, ProgramNode target) : base(sourceBlockId)
        {
            Target = target;
        }
    }
}

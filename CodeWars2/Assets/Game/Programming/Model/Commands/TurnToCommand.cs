using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    public sealed class TurnToCommand : Command
    {
        public Expression<PositionValue> Target { get; }

        public TurnToCommand(string sourceBlockId, Expression<PositionValue> target) : base(sourceBlockId)
        {
            Target = target;
        }
    }
}

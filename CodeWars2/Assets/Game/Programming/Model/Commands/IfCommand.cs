using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    public sealed class IfCommand : Command
    {
        public Expression<bool> Condition { get; }
        public SequenceCommand Then { get; }
        public SequenceCommand Else { get; }

        public IfCommand(string sourceBlockId, Expression<bool> condition,
            SequenceCommand thenBody, SequenceCommand elseBody) : base(sourceBlockId)
        {
            Condition = condition;
            Then = thenBody;
            Else = elseBody;
        }
    }
}

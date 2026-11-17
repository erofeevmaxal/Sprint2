using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    public sealed class WhileCommand : Command
    {
        public Expression<bool> Condition { get; }
        public SequenceCommand Body { get; }

        public WhileCommand(string sourceBlockId, Expression<bool> condition, SequenceCommand body) : base(sourceBlockId)
        {
            Condition = condition;
            Body = body;
        }
    }
}

using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    public sealed class TakePaintCommand : Command
    {
        public Expression<int> Amount { get; }

        public TakePaintCommand(string sourceBlockId, Expression<int> amount = null) : base(sourceBlockId)
        {
            Amount = amount;
        }
    }
}

namespace Sprint2.Programming.Model.Expressions
{
    public sealed class NotExpression : Expression<bool>
    {
        public Expression<bool> Operand { get; }

        public NotExpression(string sourceBlockId, Expression<bool> operand) : base(sourceBlockId)
        {
            Operand = operand;
        }
    }
}

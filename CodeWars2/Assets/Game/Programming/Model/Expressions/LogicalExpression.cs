namespace Sprint2.Programming.Model.Expressions
{
    public enum LogicalOperator { And, Or }

    public sealed class LogicalExpression : Expression<bool>
    {
        public LogicalOperator Operator { get; }
        public Expression<bool> Left { get; }
        public Expression<bool> Right { get; }

        public LogicalExpression(string sourceBlockId, LogicalOperator op,
            Expression<bool> left, Expression<bool> right) : base(sourceBlockId)
        {
            Operator = op;
            Left = left;
            Right = right;
        }
    }
}

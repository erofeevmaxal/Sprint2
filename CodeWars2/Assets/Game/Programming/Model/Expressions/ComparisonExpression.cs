namespace Sprint2.Programming.Model.Expressions
{
    public enum ComparisonOperator { Equal, Less, Greater }

    public sealed class ComparisonExpression : Expression<bool>
    {
        public ComparisonOperator Operator { get; }
        public Expression<int> Left { get; }
        public Expression<int> Right { get; }

        public ComparisonExpression(string sourceBlockId, ComparisonOperator op,
            Expression<int> left, Expression<int> right) : base(sourceBlockId)
        {
            Operator = op;
            Left = left;
            Right = right;
        }
    }
}

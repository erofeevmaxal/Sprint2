namespace Sprint2.Programming.Model.Expressions
{
    public enum ArithmeticOperator { Add, Subtract, Multiply, Divide }

    public sealed class ArithmeticExpression : Expression<int>
    {
        public ArithmeticOperator Operator { get; }
        public Expression<int> Left { get; }
        public Expression<int> Right { get; }

        public ArithmeticExpression(string sourceBlockId, ArithmeticOperator op,
            Expression<int> left, Expression<int> right) : base(sourceBlockId)
        {
            Operator = op;
            Left = left;
            Right = right;
        }
    }
}

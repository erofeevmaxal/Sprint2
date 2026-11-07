namespace Sprint2.Programming.Model.Expressions
{
    public sealed class ValueEqualityExpression : Expression<bool>
    {
        public ProgramNode Left { get; }
        public ProgramNode Right { get; }

        public ValueEqualityExpression(string source, ProgramNode left, ProgramNode right) : base(source)
        {
            Left = left;
            Right = right;
        }
    }
}

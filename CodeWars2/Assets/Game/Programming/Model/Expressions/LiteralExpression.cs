namespace Sprint2.Programming.Model.Expressions
{
    public sealed class LiteralExpression<T> : Expression<T>
    {
        public T Value { get; }

        public LiteralExpression(string sourceBlockId, T value) : base(sourceBlockId)
        {
            Value = value;
        }
    }
}

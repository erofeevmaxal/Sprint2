namespace Sprint2.Programming.Model.Expressions
{
    public readonly struct PositionValue
    {
        public readonly float X;
        public readonly float Y;
        public PositionValue(float x, float y) { X = x; Y = y; }
    }

    public sealed class PositionExpression : Expression<PositionValue>
    {
        public ObjectExpression Target { get; }
        public Expression<int> X { get; }
        public Expression<int> Y { get; }

        public PositionExpression(string source, ObjectExpression target) : base(source) { Target = target; }
        public PositionExpression(string source, Expression<int> x, Expression<int> y) : base(source) { X = x; Y = y; }
    }
}

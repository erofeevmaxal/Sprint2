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
        public PositionExpression(string source, ObjectExpression target) : base(source) { Target = target; }
    }
}

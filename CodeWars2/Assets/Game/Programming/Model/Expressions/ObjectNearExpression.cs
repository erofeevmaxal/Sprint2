namespace Sprint2.Programming.Model.Expressions
{
    public sealed class ObjectNearExpression : Expression<bool>
    {
        public ObjectExpression Target { get; }
        public Expression<int> Radius { get; }

        public ObjectNearExpression(string source, ObjectExpression target, Expression<int> radius) : base(source)
        {
            Target = target;
            Radius = radius;
        }
    }
}

namespace Sprint2.Programming.Model.Expressions
{
    internal sealed class AreaExpression : Expression<MapReference>
    {
        internal readonly Expression<PositionValue> First;
        internal readonly Expression<PositionValue> Second;

        internal AreaExpression(string source, Expression<PositionValue> first, Expression<PositionValue> second) : base(source)
        {
            First = first;
            Second = second;
        }
    }
}

namespace Sprint2.Programming.Model.Expressions
{
    public sealed class ObjectListLengthExpression : Expression<int>
    {
        public Expression<ObjectToken[]> List { get; }

        public ObjectListLengthExpression(string source, Expression<ObjectToken[]> list) : base(source)
        {
            List = list;
        }
    }
}

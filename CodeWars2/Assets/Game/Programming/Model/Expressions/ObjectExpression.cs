namespace Sprint2.Programming.Model.Expressions
{
    public readonly struct ObjectToken
    {
        public readonly int Id;
        public ObjectToken(int id) { Id = id; }
    }

    public enum ObjectQuery { Reference, Variable, NearestPainter, Self }

    public sealed class ObjectExpression : Expression<ObjectToken>
    {
        public ObjectQuery Query { get; }
        public int ObjectId { get; }
        public string Variable { get; }

        public ObjectExpression(string source, ObjectQuery query, int objectId = 0, string variable = null) : base(source)
        {
            Query = query;
            ObjectId = objectId;
            Variable = variable;
        }
    }
}

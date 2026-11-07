namespace Sprint2.Programming.Model.Expressions
{
    public readonly struct ObjectToken
    {
        public readonly int Id;
        public ObjectToken(int id) { Id = id; }
    }

    public enum ObjectQuery { Reference, Variable, NearestPainter, Self, Nearest, Enemy, Building, OwnBase, EnemyBase, Candidate, PlayerAnswer, ListItem }

    public sealed class ObjectExpression : Expression<ObjectToken>
    {
        public ObjectQuery Query { get; }
        public int ObjectId { get; }
        public string Variable { get; }
        public Expression<bool> Predicate { get; }
        public Expression<ObjectToken[]> List { get; }
        public Expression<int> Index { get; }

        public ObjectExpression(string source, ObjectQuery query, int objectId = 0, string variable = null,
            Expression<bool> predicate = null, Expression<ObjectToken[]> list = null, Expression<int> index = null) : base(source)
        {
            Query = query;
            ObjectId = objectId;
            Variable = variable;
            Predicate = predicate;
            List = list;
            Index = index;
        }
    }
}

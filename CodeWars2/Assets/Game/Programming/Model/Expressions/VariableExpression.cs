namespace Sprint2.Programming.Model.Expressions
{
    public sealed class VariableExpression<T> : Expression<T>
    {
        public string Name { get; }
        public VariableExpression(string source, string name) : base(source) { Name = name; }
    }
}

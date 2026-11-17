namespace Sprint2.Programming.Model.Expressions
{
    public sealed class DistanceExpression : Expression<int>
    {
        public ProgramNode Target { get; }

        public DistanceExpression(string source, ProgramNode target) : base(source) => Target = target;
    }
}

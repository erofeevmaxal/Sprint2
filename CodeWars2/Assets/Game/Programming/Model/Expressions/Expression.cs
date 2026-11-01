namespace Sprint2.Programming.Model.Expressions
{
    public abstract class Expression<T> : ProgramNode
    {
        protected Expression(string sourceBlockId) : base(sourceBlockId) { }
    }
}

using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    public sealed class MoveToObjectCommand : Command
    {
        public ObjectExpression Target { get; }
        public Expression<int> StopDistance { get; }
        public bool AvoidObstacles { get; }
        public bool Chase { get; }

        public MoveToObjectCommand(string source, ObjectExpression target, Expression<int> stopDistance, bool avoid,
            bool chase = false) : base(source)
        {
            Target = target;
            StopDistance = stopDistance;
            AvoidObstacles = avoid;
            Chase = chase;
        }
    }
}

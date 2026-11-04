using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    public sealed class LaunchObjectCommand : Command
    {
        public ObjectExpression Target { get; }
        public Expression<int> Angle { get; }
        public Expression<int> Force { get; }

        public LaunchObjectCommand(string source, ObjectExpression target, Expression<int> angle, Expression<int> force) : base(source)
        {
            Target = target;
            Angle = angle;
            Force = force;
        }
    }
}

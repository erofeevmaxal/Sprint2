using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    internal sealed class CannonCommand : Command
    {
        internal ObjectExpression Target { get; }
        internal bool Enabled { get; }

        internal CannonCommand(string source, ObjectExpression target, bool enabled) : base(source)
        {
            Target = target;
            Enabled = enabled;
        }
    }
}

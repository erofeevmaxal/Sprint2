using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    public sealed class TargetMovementCommand : Command
    {
        public ProgramNode Target { get; }
        public Expression<int> StopDistance { get; }
        public bool Navigate { get; }
        public bool Push { get; }

        public TargetMovementCommand(string source, ProgramNode target, Expression<int> distance = null,
            bool navigate = false, bool push = false) : base(source)
        {
            Target = target;
            StopDistance = distance;
            Navigate = navigate;
            Push = push;
        }
    }
}

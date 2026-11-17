using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    public enum ShootingAction { Shoot, Start, Stop, SetRange }

    public sealed class ShootingCommand : Command
    {
        public ShootingAction Action { get; }
        public ProgramNode Target { get; }
        public Expression<int> Range { get; }
        public bool RandomRange { get; }

        public ShootingCommand(string source, ShootingAction action, ProgramNode target = null,
            Expression<int> range = null, bool randomRange = false) : base(source)
        {
            Action = action;
            Target = target;
            Range = range;
            RandomRange = randomRange;
        }
    }
}

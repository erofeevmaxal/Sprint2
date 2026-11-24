namespace Sprint2.Programming.Model.Commands
{
    public enum ShootingAction { Shoot, Start, Stop }

    public sealed class ShootingCommand : Command
    {
        public ShootingAction Action { get; }
        public ProgramNode Target { get; }

        public ShootingCommand(string source, ShootingAction action, ProgramNode target = null) : base(source)
        {
            Action = action;
            Target = target;
        }
    }
}

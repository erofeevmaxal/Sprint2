using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    public sealed class WaitCommand : Command
    {
        public float Seconds { get; }
        public Expression<bool> Condition { get; }

        public WaitCommand(string source, float seconds = 0, Expression<bool> condition = null) : base(source)
        {
            Seconds = seconds;
            Condition = condition;
        }
    }
}

using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    public sealed class WaitCommand : Command
    {
        public float Seconds { get; }
        public Expression<bool> Condition { get; }
        public Expression<int> Duration { get; }

        public WaitCommand(string source, float seconds = 0, Expression<bool> condition = null, Expression<int> duration = null) : base(source)
        {
            Seconds = seconds;
            Condition = condition;
            Duration = duration;
        }
    }
}

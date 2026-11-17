using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    internal sealed class ExploreCommand : Command
    {
        public Expression<MapReference> Area { get; }
        public Expression<int> Interval { get; }
        public SequenceCommand Body { get; }

        public ExploreCommand(string source, Expression<MapReference> area, Expression<int> interval,
            SequenceCommand body) : base(source)
        {
            Area = area;
            Interval = interval;
            Body = body;
        }
    }

    public sealed class BreakCommand : Command
    {
        public BreakCommand(string source) : base(source) { }
    }
}

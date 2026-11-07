using Sprint2.Programming.Model.Expressions;

namespace Sprint2.Programming.Model.Commands
{
    internal enum PointMovement { Move, Flee, Explore }

    internal sealed class PointMovementCommand : Command
    {
        internal readonly PointMovement Mode;
        internal readonly Expression<PositionValue> Point;
        internal readonly Expression<MapReference> Area;
        internal readonly Expression<bool> Predicate;

        internal PointMovementCommand(string source, PointMovement mode, Expression<PositionValue> point = null,
            Expression<MapReference> area = null, Expression<bool> predicate = null) : base(source)
        {
            Mode = mode;
            Point = point;
            Area = area;
            Predicate = predicate;
        }
    }
}

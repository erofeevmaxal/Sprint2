namespace Sprint2.Programming.Model.Expressions
{
    public enum WorldValue
    {
        ObjectTeam, ObjectType, BuildingOwner, BuildingPercent, NearbyObjects, MatchingObjects,
        SourcePaint, SourceConnected, NearestConnectedPoint,
        AbilityKind, AbilityReady, AbilityCost, RequestReady, BuildingKind, BuildingArea, BuildingAvailable,
        HasPaint
    }

    public enum ObjectKind { Building, Robot, Upgrade, Wall, Ability = Upgrade }
    public enum TeamColor { Neutral = -1, Blue, Red }
    public enum TerritoryShare { Own, Enemy, Neutral }
    public enum AbilityKind
    {
        None, Builder, Pusher, Painter, Dash,
        ExtraBullet, ParallelLayer, SideSpray, Ricochet,
        WallPainting, PaintStorage, PaintEfficiency, RemotePaint
    }

    public sealed class WorldExpression<T> : Expression<T>
    {
        public WorldValue Value { get; }
        public ObjectExpression Target { get; }
        public Expression<int> Radius { get; }
        public Expression<bool> Predicate { get; }
        public TerritoryShare Share { get; }

        public WorldExpression(string source, WorldValue value, ObjectExpression target = null,
            Expression<int> radius = null, Expression<bool> predicate = null, TerritoryShare share = default) : base(source)
        {
            Value = value;
            Target = target;
            Radius = radius;
            Predicate = predicate;
            Share = share;
        }
    }
}

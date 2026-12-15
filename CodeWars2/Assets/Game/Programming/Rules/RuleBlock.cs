using System;

namespace Sprint2.Programming.Rules
{
    // Numeric IDs are stored in player drafts. Leave retired values unused.
    public enum BlockKind
    {
        Empty = 0, Enemy = 1, Nearby = 2, AtPoint = 4, Always = 5,
        Move = 6, Retreat = 7, Patrol = 8, Explore = 9, Stop = 10, Shoot = 11, Wait = 13,
        Turn = 14, SendSignal = 15, Signal = 16
    }

    public enum RuleTarget
    {
        Enemy = 0, Ally = 1, Condition = 4, Point = 5, Forward = 6, Any = 7,
        SignalPosition = 8, SignalObject = 9, Signal = 10, ConditionPosition = 11
    }
    public enum ExploreArea { All, Own, Enemy }

    [Serializable]
    public sealed class RuleBlock
    {
        internal static readonly BlockKind[] Tests = { BlockKind.Enemy, BlockKind.Signal, BlockKind.AtPoint, BlockKind.Always };
        internal static readonly BlockKind[] Actions =
        {
            BlockKind.Move, BlockKind.Shoot, BlockKind.Wait, BlockKind.Retreat,
            BlockKind.Patrol, BlockKind.Turn, BlockKind.Explore, BlockKind.SendSignal, BlockKind.Stop
        };

        public BlockKind Kind;
        public RuleTarget Target;
        public int Point;
        public int End;
        public int Amount;
        public ExploreArea Area;
        public bool WholePath;
        public SignalColor Signal;
        public SignalMode Mode;

        public RuleBlock(BlockKind kind = BlockKind.Empty, RuleBlock condition = null)
        {
            Kind = kind;
            Target = kind == BlockKind.Shoot ? RuleTarget.Forward :
                HasTarget && condition?.Sight == true ? RuleTarget.Condition : RuleTarget.Enemy;
            Amount = kind switch
            {
                BlockKind.Nearby => 5,
                BlockKind.Retreat => 4,
                BlockKind.AtPoint or BlockKind.Wait or BlockKind.SendSignal => 1,
                _ => 0
            };
        }

        public bool Sight => Kind is BlockKind.Enemy or BlockKind.Nearby;
        public bool HasTarget => Kind is BlockKind.Move or BlockKind.Retreat or BlockKind.Shoot or BlockKind.Turn;
        public bool SendsData => Kind == BlockKind.SendSignal && Mode != SignalMode.Off &&
            (Point != 0 || Target is RuleTarget.Condition or RuleTarget.ConditionPosition or RuleTarget.Signal);
        public bool UsesSignal => (HasTarget || SendsData) && Target == RuleTarget.Signal;
        public bool NeedsPoint => Kind is BlockKind.Patrol or BlockKind.AtPoint || SendsData && Point != 0 ||
            (Sight || HasTarget) && Target == RuleTarget.Point;
        public bool Uses(int id) => NeedsPoint && Point == id || Kind == BlockKind.Patrol && End == id;

        public bool Supported(bool test) => test && Sight || Array.IndexOf(test ? Tests : Actions, Kind) >= 0;

        public bool CanTarget(RuleTarget target, RuleBlock condition, RuleBook book)
        {
            if (Sight) return target is RuleTarget.Enemy or RuleTarget.Ally or RuleTarget.Any or RuleTarget.Point;
            if (!HasTarget && Kind != BlockKind.SendSignal) return false;

            if (target == RuleTarget.Signal) return condition?.Kind == BlockKind.Signal;
            if (target is RuleTarget.Condition or RuleTarget.ConditionPosition)
            {
                if (condition == null || !condition.Sight && condition.Kind != BlockKind.AtPoint) return false;
                if (condition.Sight && condition.Target != RuleTarget.Point)
                    return Kind != BlockKind.Shoot || condition.Target != RuleTarget.Ally;

                var marker = book.Find(condition.Point);
                return marker is { IsPath: false } && (marker.IsObject || target == RuleTarget.ConditionPosition);
            }
            if (Kind == BlockKind.SendSignal) return target == RuleTarget.Point;

            return target switch
            {
                RuleTarget.Enemy or RuleTarget.Point => true,
                RuleTarget.Ally => Kind != BlockKind.Shoot,
                RuleTarget.Forward => Kind == BlockKind.Shoot,
                _ => false
            };
        }

        public bool Valid(RuleBook book, RuleBlock condition)
        {
            if (!Supported(condition == null)) return false;
            if ((HasTarget || Sight || SendsData && Point == 0) && !CanTarget(Target, condition, book)) return false;
            if (Kind == BlockKind.SendSignal && Mode == SignalMode.Timed && Amount <= 0) return false;
            if (!NeedsPoint) return true;

            var point = book.Find(Point);
            if (point == null) return false;
            if (Kind != BlockKind.Patrol) return !point.IsPath;
            if (End != 0) return End != Point && !point.IsPath && book.Find(End) is { IsPath: false };
            return point.IsPath && point.Vertices.Count >= 2 &&
                point.Vertices.TrueForAll(v => v.Marker == 0 || book.Find(v.Marker) is { IsPath: false });
        }
    }
}

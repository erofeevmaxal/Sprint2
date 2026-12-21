using System;

namespace Sprint2.Programming.Rules
{
    // Numeric IDs are stored in player drafts. Leave retired values unused.
    public enum BlockKind
    {
        Empty = 0, Enemy = 1, Nearby = 2, AtPoint = 4, Always = 5,
        Move = 6, Retreat = 7, Patrol = 8, Explore = 9, Stop = 10, Shoot = 11, Wait = 13,
        Turn = 14, SendSignal = 15, Signal = 16, Damaged = 17, Died = 18, Paint = 19, Health = 20, Zone = 21
    }

    public enum RuleTarget
    {
        Enemy = 0, Ally = 1, Condition = 4, Point = 5, Forward = 6, Any = 7,
        SignalPosition = 8, SignalObject = 9, Signal = 10, ConditionPosition = 11, SelfPosition = 12, Path = 13,
        Self = 14, Direction = 15
    }
    public enum TurnDirection { Up, UpRight, Right, DownRight, Down, DownLeft, Left, UpLeft }
    public enum ExploreArea { All, Own, Enemy }
    public enum PaintTest { Empty, Full, BelowHalf, AboveHalf }

    [Serializable]
    public sealed class RuleBlock
    {
        internal static readonly BlockKind[] Tests =
        {
            BlockKind.Enemy, BlockKind.Signal, BlockKind.Damaged, BlockKind.Died, BlockKind.Health, BlockKind.AtPoint,
            BlockKind.Paint, BlockKind.Zone, BlockKind.Always
        };
        internal static readonly BlockKind[] Actions =
        {
            BlockKind.Move, BlockKind.Shoot, BlockKind.Wait, BlockKind.Retreat,
            BlockKind.Turn, BlockKind.Explore, BlockKind.SendSignal, BlockKind.Stop
        };

        public BlockKind Kind;
        public RuleTarget Target;
        public int Point;
        public int End;
        public int Amount;
        public bool MinimumDistance;
        public ExploreArea Area;
        public bool OwnZone;
        public bool WholePath;
        public bool Direct;
        public bool FreeNearby;
        public bool OnlyIfEnoughPaint;
        public TurnDirection Direction;
        public bool RelativeTurn;
        public PaintTest Paint;
        // Fractions use sixths so both halves and thirds are exact.
        public int HealthSixths = 4;
        public bool AboveHealth;
        public SignalColor Signal;
        public SignalMode Mode;

        public RuleBlock(BlockKind kind = BlockKind.Empty, RuleBlock condition = null, RuleBook book = null)
        {
            // Patrol is the legacy numeric ID for a path move.
            Kind = kind == BlockKind.Patrol ? BlockKind.Move : kind;
            if (kind == BlockKind.SendSignal) Mode = SignalMode.Pulse;
            Target = kind switch
            {
                BlockKind.Move or BlockKind.Shoot when condition?.Kind == BlockKind.Health => RuleTarget.Condition,
                BlockKind.Move => RuleTarget.Point,
                BlockKind.Patrol => RuleTarget.Path,
                BlockKind.Shoot => RuleTarget.Forward,
                BlockKind.Damaged or BlockKind.Died or BlockKind.Health => RuleTarget.Ally,
                BlockKind.Turn when condition?.Kind is BlockKind.Damaged or BlockKind.Health => RuleTarget.Condition,
                BlockKind.Turn or BlockKind.Retreat when condition?.Sight == true => RuleTarget.Condition,
                _ => RuleTarget.Enemy
            };

            if (book != null && (kind == BlockKind.Move && Target == RuleTarget.Point || kind == BlockKind.AtPoint))
                Point = book.DefaultMarker?.Id ?? 0;
            if (book != null && kind == BlockKind.Patrol)
                Point = book.Points.Find(book.ValidPath)?.Id ?? 0;

            Amount = kind switch
            {
                BlockKind.Nearby => 5,
                BlockKind.Retreat => 4,
                BlockKind.AtPoint or BlockKind.Wait or BlockKind.SendSignal => 1,
                _ => 0
            };
        }

        public bool SignalOff => Kind == BlockKind.Signal && Mode == SignalMode.Off;
        public bool SignalSwitched => Kind == BlockKind.Signal && Mode == SignalMode.Switched;
        public bool PathMove => Kind == BlockKind.Move && Target == RuleTarget.Path;
        public bool ForwardMove => Kind == BlockKind.Move && Target == RuleTarget.Forward;
        public bool DirectionTurn => Kind == BlockKind.Turn && Target == RuleTarget.Direction;
        public int TurnDegrees => ((int)Direction > 4 ? (int)Direction - 8 : (int)Direction) * 45;

        public void SetTarget(RuleTarget target, int point = 0)
        {
            if (Kind == BlockKind.Move && target != Target)
            {
                if (target == RuleTarget.Forward) Amount = 1;
                else if (ForwardMove || target == RuleTarget.Path) Amount = 0;
                End = 0;
            }

            Target = target;
            Point = point;
        }

        public bool RobotFilter => CombatEvent || Kind == BlockKind.Health;
        public bool CombatEvent => Kind is BlockKind.Damaged or BlockKind.Died;
        public bool OwnDeath => Kind == BlockKind.Died && Target == RuleTarget.Self;
        public bool Sight => Kind is BlockKind.Enemy or BlockKind.Nearby;
        public bool HasTarget => Kind is BlockKind.Move or BlockKind.Retreat or BlockKind.Shoot or BlockKind.Turn;
        public bool SendsData => Kind == BlockKind.SendSignal && Mode != SignalMode.Off &&
            (Point != 0 || Target is RuleTarget.Condition or RuleTarget.ConditionPosition or RuleTarget.Signal or RuleTarget.SelfPosition);
        public bool UsesSignal => (HasTarget || SendsData) && Target == RuleTarget.Signal;
        public bool NeedsPoint => PathMove || Kind == BlockKind.AtPoint || SendsData && Point != 0 ||
            (Sight || RobotFilter || HasTarget) && Target == RuleTarget.Point;
        public bool Uses(int id) => NeedsPoint && Point == id || PathMove && End == id;

        public bool Supported(bool test) => test && Sight || Array.IndexOf(test ? Tests : Actions, Kind) >= 0;

        public bool CanTarget(RuleTarget target, RuleBlock condition, RuleBook book, bool hasSignal = false)
        {
            if (target == RuleTarget.Self && Kind is BlockKind.Died or BlockKind.Health) return true;
            if (Sight || RobotFilter) return target is RuleTarget.Enemy or RuleTarget.Ally or RuleTarget.Any or RuleTarget.Point;
            if (!HasTarget && Kind != BlockKind.SendSignal) return false;

            if (target == RuleTarget.Signal) return hasSignal || condition is { Kind: BlockKind.Signal, SignalOff: false };
            if (target is RuleTarget.Condition or RuleTarget.ConditionPosition)
            {
                if (condition?.Kind is BlockKind.Damaged or BlockKind.Health) return target == RuleTarget.Condition;
                if (condition == null || !condition.Sight && condition.Kind != BlockKind.AtPoint) return false;
                if (condition.Sight && condition.Target != RuleTarget.Point) return target == RuleTarget.Condition;

                var marker = book.Find(condition.Point);
                return marker is { IsPath: false } && marker.IsObject == (target == RuleTarget.Condition);
            }
            if (Kind == BlockKind.SendSignal) return target is RuleTarget.Point or RuleTarget.SelfPosition;

            return target switch
            {
                RuleTarget.Enemy or RuleTarget.Point => true,
                RuleTarget.Ally => true,
                RuleTarget.Forward => Kind is BlockKind.Shoot or BlockKind.Move,
                RuleTarget.Path => Kind == BlockKind.Move,
                RuleTarget.Direction => Kind == BlockKind.Turn,
                _ => false
            };
        }

        public bool Valid(RuleBook book, RuleBlock condition, bool hasSignal = false)
        {
            if (!Supported(condition == null)) return false;
            if (Kind == BlockKind.Health && (HealthSixths is < 1 or > 6 || Amount is < 0 or > 20)) return false;
            if (DirectionTurn && (uint)Direction > (uint)TurnDirection.UpLeft) return false;
            if (FreeNearby && (Kind != BlockKind.Move || ForwardMove || PathMove || Amount is < 1 or > 20)) return false;
            if ((HasTarget || Sight || RobotFilter || SendsData && Point == 0) &&
                !CanTarget(Target, condition, book, hasSignal)) return false;
            if ((ForwardMove && WholePath || Kind == BlockKind.SendSignal && Mode == SignalMode.Timed) && Amount <= 0) return false;
            if (!NeedsPoint) return true;

            var point = book.Find(Point);
            if (point == null) return false;
            if (Kind is BlockKind.Died or BlockKind.Health) return point.IsRobot;
            if (Kind == BlockKind.Damaged) return point.IsObject;
            if (!PathMove) return !point.IsPath;
            if (End != 0) return End != Point && !point.IsPath && book.Find(End) is { IsPath: false };
            return book.ValidPath(point);
        }
    }
}

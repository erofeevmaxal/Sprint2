using System;

namespace Sprint2.Programming.Rules
{
    // Numeric IDs are stored in player drafts. Leave retired values unused.
    public enum BlockKind
    {
        Empty = 0, Enemy = 1, Nearby = 2, AtPoint = 4, Always = 5,
        Move = 6, Retreat = 7, Patrol = 8, Explore = 9, Stop = 10, Shoot = 11, Wait = 13
    }

    public enum RuleTarget { Enemy = 0, Ally = 1, Condition = 4, Point = 5, Forward = 6 }
    public enum ExploreArea { All, Own, Enemy }

    [Serializable]
    public sealed class RuleBlock
    {
        internal static readonly BlockKind[] Tests = { BlockKind.Enemy, BlockKind.Nearby, BlockKind.AtPoint, BlockKind.Always };
        internal static readonly BlockKind[] Actions =
        {
            BlockKind.Move, BlockKind.Shoot, BlockKind.Wait, BlockKind.Retreat,
            BlockKind.Patrol, BlockKind.Explore, BlockKind.Stop
        };

        public BlockKind Kind;
        public RuleTarget Target;
        public int Point;
        public int End;
        public int Amount;
        public ExploreArea Area;

        public RuleBlock(BlockKind kind = BlockKind.Empty, RuleBlock condition = null)
        {
            Kind = kind;
            Target = CanTarget(RuleTarget.Condition, condition) ? RuleTarget.Condition : RuleTarget.Enemy;
            Amount = kind switch
            {
                BlockKind.Nearby => 5,
                BlockKind.Retreat => 4,
                BlockKind.AtPoint or BlockKind.Wait => 1,
                _ => 0
            };
        }

        public bool HasTarget => Kind is BlockKind.Move or BlockKind.Retreat or BlockKind.Shoot;
        public bool NeedsPoint => Kind is BlockKind.Patrol or BlockKind.AtPoint || HasTarget && Target == RuleTarget.Point;
        public bool Uses(int id) => NeedsPoint && Point == id || Kind == BlockKind.Patrol && End == id;

        public bool Supported(bool test) => Array.IndexOf(test ? Tests : Actions, Kind) >= 0;

        public bool CanTarget(RuleTarget target, RuleBlock condition)
        {
            if (Kind == BlockKind.Nearby) return target is RuleTarget.Enemy or RuleTarget.Ally;
            if (!HasTarget) return false;

            return target switch
            {
                RuleTarget.Enemy or RuleTarget.Point => true,
                RuleTarget.Ally => Kind != BlockKind.Shoot,
                RuleTarget.Forward => Kind == BlockKind.Shoot,
                RuleTarget.Condition => condition?.Kind == BlockKind.Enemy ||
                    condition?.Kind == BlockKind.Nearby && (condition.Target == RuleTarget.Enemy ||
                        condition.Target == RuleTarget.Ally && Kind != BlockKind.Shoot),
                _ => false
            };
        }

        public bool Valid(RuleBook book, RuleBlock condition) =>
            Supported(condition == null)
            && (!(HasTarget || Kind == BlockKind.Nearby) || CanTarget(Target, condition))
            && (!NeedsPoint || book.Find(Point) != null)
            && (Kind != BlockKind.Patrol || End != Point && book.Find(End) != null);
    }
}

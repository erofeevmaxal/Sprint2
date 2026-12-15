using Sprint2.Programming.Model;
using Sprint2.Programming.Rules;
using Unity.Mathematics;

namespace Sprint2.Match
{
    internal static class PracticeOpponent
    {
        // The first opponent patrols its own paint and engages only a robot that approaches.
        internal static RobotProgram Scout()
        {
            var book = new RuleBook();
            var patrol = book.Add();
            var nearby = new RuleBlock(BlockKind.Enemy) { Target = RuleTarget.Enemy, Amount = 5 };
            patrol.Lines.Add(new RuleLine
            {
                Test = nearby,
                Actions = { new RuleBlock(BlockKind.Shoot) { Target = RuleTarget.Condition }, new RuleBlock(BlockKind.Wait) { Amount = 1 } }
            });
            patrol.Lines.Add(new RuleLine
            {
                Test = new RuleBlock(BlockKind.Always),
                Actions = { new RuleBlock(BlockKind.Explore) { Area = ExploreArea.Own } }
            });
            return RuleCompiler.Compile(patrol, book);
        }

        internal static RobotProgram Support(float2 rally, float2 enemyBase)
        {
            var book = new RuleBook();
            var post = book.Place(rally);
            var target = book.Place(enemyBase);
            var support = book.Add();
            var nearby = new RuleBlock(BlockKind.Enemy) { Target = RuleTarget.Enemy, Amount = 5 };
            support.Lines.Add(new RuleLine
            {
                Test = nearby,
                Actions = { new RuleBlock(BlockKind.Shoot) { Target = RuleTarget.Condition }, new RuleBlock(BlockKind.Wait) }
            });
            support.Lines.Add(new RuleLine
            {
                Test = new RuleBlock(BlockKind.AtPoint) { Point = post.Id, Amount = 2 },
                Actions = { new RuleBlock(BlockKind.Shoot) { Target = RuleTarget.Point, Point = target.Id },
                    new RuleBlock(BlockKind.Wait) }
            });
            support.Lines.Add(new RuleLine
            {
                Test = new RuleBlock(BlockKind.Always),
                Actions = { new RuleBlock(BlockKind.Move) { Target = RuleTarget.Point, Point = post.Id } }
            });
            return RuleCompiler.Compile(support, book);
        }
    }
}

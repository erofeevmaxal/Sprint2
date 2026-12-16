using Sprint2.Match;
using Sprint2.Programming.Model;
using Sprint2.Programming.Rules;
using UnityEngine;

namespace Sprint2.Training
{
    public static class CoursePriorityLab
    {
        public static void Seed(RuleProgram draft, int post, int turnaround)
        {
            draft.Lines.Add(new RuleLine
            {
                Test = new RuleBlock(BlockKind.Always),
                Actions = { new RuleBlock(BlockKind.Move) { Target = RuleTarget.Path, Point = turnaround, End = post } }
            });
            draft.Lines.Add(new RuleLine
            {
                Test = new RuleBlock(BlockKind.AtPoint) { Point = post, Amount = 1 },
                Actions = { new RuleBlock(BlockKind.Stop) }
            });
        }

        public static bool IsOriginal(RuleProgram draft, RuleBook book) =>
            draft?.Lines.Count == 2 && IsOriginal(draft.Lines[0], draft.Lines[1], book);

        internal static bool IsOriginal(RobotProgram snapshot)
        {
            var commands = snapshot.InitialState.Body.Commands;
            return commands.Count == 1 && commands[0] is ChooseLine selection && selection.Lines.Count == 2 &&
                IsOriginal(selection.Lines[0].Line, selection.Lines[1].Line, selection.Book);
        }

        private static bool IsOriginal(RuleLine general, RuleLine atPost, RuleBook book)
        {
            if (general.Test.Kind != BlockKind.Always || general.Actions.Count != 1 ||
                atPost.Test.Kind != BlockKind.AtPoint || atPost.Test.Amount != 1 ||
                atPost.Actions.Count != 1 || atPost.Actions[0].Kind != BlockKind.Stop) return false;

            var patrol = general.Actions[0];
            return patrol.PathMove && atPost.Test.Point == patrol.End &&
                book.Find(patrol.Point) is Waypoint turnaround && book.Find(patrol.End) is Waypoint post &&
                Vector2.Distance(turnaround.Position, (Vector2)TrainingArena.WaypointB) <= CourseRules.MarkerTolerance &&
                Vector2.Distance(post.Position, (Vector2)TrainingArena.WaypointA) <= CourseRules.MarkerTolerance;
        }
    }
}

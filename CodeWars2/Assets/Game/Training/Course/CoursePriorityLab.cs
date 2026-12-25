using System.Collections.Generic;
using Sprint2.Match;
using Sprint2.Programming.Model;
using Sprint2.Programming.Rules;
using UnityEngine;

namespace Sprint2.Training
{
    public static class CoursePriorityLab
    {
        public static void Seed(RuleProgram draft, RuleBook book, int post, int turnaround)
        {
            var path = book.AddPath(new List<RouteVertex>
            {
                new() { Marker = turnaround, Position = book.Find(turnaround).Position },
                new() { Marker = post, Position = book.Find(post).Position }
            });
            draft.Lines.Add(new RuleLine
            {
                Test = new RuleBlock(BlockKind.Always),
                Actions = { new RuleBlock(BlockKind.Move) { Target = RuleTarget.Path, Point = path.Id } }
            });
            draft.Lines.Add(new RuleLine
            {
                Test = new RuleBlock(BlockKind.AtPoint) { Point = post, Amount = 1 },
                Actions = { new RuleBlock(BlockKind.Stop) }
            });
        }

        public static bool IsOriginal(RuleProgram draft, RuleBook book) =>
            draft?.Lines.Count == 2 && IsPatrol(draft.Lines[0], draft.Lines[1], book);

        internal static bool IsOriginal(RobotProgram snapshot)
        {
            var commands = snapshot.InitialState.Body.Commands;
            return commands.Count == 1 && commands[0] is ChooseLine selection && selection.Lines.Count == 2 &&
                IsPatrol(selection.Lines[0].Line, selection.Lines[1].Line, selection.Book);
        }

        internal static bool IsPatrol(RuleLine general, RuleLine atPost, RuleBook book)
        {
            if (general.Test.Kind != BlockKind.Always || general.Actions.Count != 1 ||
                atPost.Test.Kind != BlockKind.AtPoint || atPost.Test.Amount != 1 ||
                atPost.Actions.Count != 1 || atPost.Actions[0].Kind != BlockKind.Stop) return false;

            var patrol = general.Actions[0];
            return !general.Paired && !atPost.Paired && patrol.PathMove && !patrol.WholePath &&
                CourseRules.Near(book.Find(atPost.Test.Point), (Vector2)TrainingArena.WaypointA) &&
                CourseRules.ReturnRoute(book.Find(patrol.Point), book);
        }
    }
}

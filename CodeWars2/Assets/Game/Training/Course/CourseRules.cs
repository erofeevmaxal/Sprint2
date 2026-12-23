using Sprint2.Match;
using Sprint2.Programming.Rules;
using UnityEngine;

namespace Sprint2.Training
{
    public static class CourseRules
    {
        public const float MarkerTolerance = 1f;

        // The lesson and the assignment check must agree, even after reopening a saved draft.
        public static bool Matches(CourseTask task, RuleProgram draft, RuleBook book)
        {
            if (book == null || draft == null || draft.Lines.Count == 0 || draft.Error(book) != null)
                return false;

            if (task == CourseTask.Guard && draft.Lines.Count == 2 &&
                CoursePriorityLab.IsPatrol(draft.Lines[1], draft.Lines[0], book)) return true;

            var steps = task == CourseTask.Guard ? WorkshopPlans.RebuildGuard : WorkshopPlans.For(task, draft);
            if (steps == null) return false;
            foreach (var step in steps)
                if (!step.Reached(draft, book, null)) return false;
            return ExtraInstruction(steps, draft) == null;
        }

        internal static string ExtraInstruction(WorkshopStep[] steps, RuleProgram draft)
        {
            for (int row = 0; row < draft.Lines.Count; row++)
            {
                int expected = 0;
                bool paired = false;
                foreach (var step in steps)
                {
                    if (step.Row != row || step.Part != WorkshopPart.Kind) continue;
                    if (step.Column >= 0) expected++;
                    if (step.Column == WorkshopStep.SecondTest) paired = true;
                }

                var line = draft.Lines[row];
                if (expected == 0) return $"Удали лишнюю строку {row + 1}.";
                if (line.Paired && !paired) return $"Убери второе условие в строке {row + 1}.";
                if (line.Actions.Count > expected) return $"Убери лишнее действие в строке {row + 1}.";
            }
            return null;
        }

        internal static bool Near(Waypoint marker, Vector2 position) =>
            marker is { IsPath: false, IsObject: false } &&
            Vector2.Distance(marker.Position, position) <= MarkerTolerance;

        // A vertex can be a free click or a reference to a marker that has since moved.
        private static bool Near(RouteVertex vertex, RuleBook book, Vector2 position) =>
            vertex.Marker == 0 ? Vector2.Distance(vertex.Position, position) <= MarkerTolerance :
                Near(book.Find(vertex.Marker), position);

        internal static bool StartsAtA(Waypoint path, RuleBook book) =>
            path is { IsPath: true } && Near(path.Vertices[0], book, (Vector2)TrainingArena.WaypointA);

        internal static bool DrawnRoute(Waypoint path, RuleBook book) =>
            StartsAtA(path, book) && path.Vertices.Count > 1 &&
            Near(path.Vertices[^1], book, (Vector2)TrainingArena.WaypointB);

        internal static bool ReturnRoute(Waypoint path, RuleBook book) =>
            path is { IsPath: true } && path.Vertices.Count == 2 &&
            Near(path.Vertices[0], book, (Vector2)TrainingArena.WaypointB) &&
            Near(path.Vertices[1], book, (Vector2)TrainingArena.WaypointA);
    }
}

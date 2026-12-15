using Sprint2.Match;
using Sprint2.Programming.Rules;
using UnityEngine;
using static Sprint2.Programming.Rules.BlockKind;

namespace Sprint2.Training
{
    public static class CourseRules
    {
        public const float MarkerTolerance = 1f;

        // Evaluate the actual order at assignment. Later draft edits do not change an assigned snapshot.
        public static bool Matches(CourseTask task, RuleProgram draft, RuleBook book)
        {
            if (draft == null || draft.Lines.Count == 0 || draft.Error(book) != null) return false;
            var first = draft.Lines[0];
            var action = first.Actions[0];
            var second = draft.Lines.Count > 1 ? draft.Lines[1] : null;
            bool always = first.Test.Kind == Always;
            bool fallback = second?.Test.Kind == Always;
            bool waitFallback = fallback && second.Actions[0].Kind == Wait;
            var a = (Vector2)TrainingArena.WaypointA;
            var b = (Vector2)TrainingArena.WaypointB;

            bool Near(int id, Vector2 at) => book.Find(id) is Waypoint point &&
                Vector2.Distance(point.Position, at) <= MarkerTolerance;
            bool MoveTo(RuleBlock block, Vector2 at) => block.Kind == Move && block.Target == RuleTarget.Point &&
                block.Amount == 0 && Near(block.Point, at);
            bool Route(RuleLine row, out int next)
            {
                var start = row.Actions[0];
                if (start.Kind == Patrol && Near(start.Point, a) && Near(start.End, b))
                {
                    next = 1;
                    return true;
                }
                next = 2;
                return row.Actions.Count >= 2 && MoveTo(start, a) && MoveTo(row.Actions[1], b);
            }

            bool search = always && action.Kind == Explore;
            bool forward = always && action.Kind == Shoot && action.Target == RuleTarget.Forward;
            bool attacksEnemy = action.Kind == Shoot && action.Target is RuleTarget.Condition or RuleTarget.Enemy;
            bool nearby = first.Test.Sight;
            switch (task)
            {
                case CourseTask.Waypoint:
                case CourseTask.TankShield:
                    return always && MoveTo(action, a);
                case CourseTask.Patrol:
                    return always && Route(first, out int next) && first.Actions.Count > next &&
                        first.Actions[next].Kind == Wait && first.Actions[next].Amount == 2;
                case CourseTask.Guard:
                    if (!fallback || first.Test.Kind != AtPoint || !Near(first.Test.Point, a) ||
                        first.Test.Amount != 1 || action.Kind != Stop) return false;
                    var route = second.Actions[0];
                    return MoveTo(route, a) || (route.Kind == Patrol && Near(route.Point, b) && Near(route.End, a));
                case CourseTask.Escort:
                    return nearby && first.Test.Target == RuleTarget.Ally && first.Test.Amount == 5 &&
                        action.Kind == Move && action.Target is (RuleTarget.Ally or RuleTarget.Condition) &&
                        action.Amount == 2 && waitFallback;
                case CourseTask.Retreat:
                    return nearby && first.Test.Target == RuleTarget.Enemy && first.Test.Amount == 6 &&
                        action.Kind == Retreat && action.Target is (RuleTarget.Enemy or RuleTarget.Condition) &&
                        action.Amount == 5 && waitFallback;
                case CourseTask.Ram:
                    return first.Test.Sight && first.Test.Target == RuleTarget.Enemy && attacksEnemy;
                case CourseTask.ScoutHome: return search && action.Area == ExploreArea.Own;
                case CourseTask.ScoutEnemy: return search && action.Area == ExploreArea.Enemy;
                case CourseTask.ScoutAll: return search && action.Area == ExploreArea.All;
                case CourseTask.HeavySplash:
                case CourseTask.SprayFan:
                case CourseTask.TerritoryClock: return forward;
                case CourseTask.RangeGate:
                    return nearby && first.Test.Target == RuleTarget.Enemy && first.Test.Amount == 3 &&
                        attacksEnemy && waitFallback && first.Actions.Count == 1 && second.Actions.Count == 1;
                case CourseTask.ReserveShot:
                    return always && action.Kind == Shoot && action.Target == RuleTarget.Enemy && first.Actions.Count == 1;
                case CourseTask.FiringPosition:
                    return always && action.Kind == Shoot && action.Target == RuleTarget.Enemy &&
                        first.Actions.Count == 2 && MoveTo(first.Actions[1], a);
                case CourseTask.PatrolDefense:
                    return nearby && first.Test.Target == RuleTarget.Enemy &&
                        attacksEnemy && fallback && Route(second, out _);
                default: return false;
            }
        }
    }
}

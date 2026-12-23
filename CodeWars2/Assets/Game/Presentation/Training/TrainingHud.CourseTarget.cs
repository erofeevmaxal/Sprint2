using Sprint2.Match;
using UnityEngine;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private bool CourseTarget(out Vector3 point, out string label)
        {
            var lesson = TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise);
            point = CellCenter(TrainingArena.ShooterCell);
            label = null;
            if (lastPhase == Phase.Deploy) return true;
            if (lastPhase == Phase.Assign) return Position(arena.Shooter, out point);
            if (lastPhase == Phase.Edit)
            {
                if (Controls.Editor.LessonPathTarget(out var next, out _))
                {
                    point = next;
                    return true;
                }
                if (lesson.Task != CourseTask.Waypoint) return false;
                point = (Vector2)TrainingArena.WaypointA;
                return true;
            }

            // Only keep markers that add information the player cannot read from the field.
            if (lastPhase == Phase.Passed && lesson.Task == CourseTask.HeavySplash)
            {
                label = $"+{arena.RoleMeasure:0} здоровья";
                return Position(arena.Ally, out point);
            }
            if (lastPhase is not (Phase.Contact or Phase.Observe)) return false;
            switch (lesson.Task)
            {
                case CourseTask.RangeGate:
                    if (!Position(arena.Enemy, out point) || !Position(arena.Shooter, out var student)) return false;
                    label = $"До врага {Vector3.Distance(student, point):0.0} кл.";
                    return true;
                case CourseTask.Reinforcement:
                    return Position(arena.StageProgress < 2 ? arena.Ally : arena.Reinforcement, out point);
                case CourseTask.Signal:
                case CourseTask.Send:
                    point = (Vector2)TrainingArena.WaypointA;
                    return arena.StageProgress > 0;
                case CourseTask.HeavySplash:
                    return Position(arena.Ally, out point);
                case CourseTask.PatrolDefense:
                    return Position(arena.Enemy, out point);
                default:
                    return false;
            }
        }

        private void FrameCourse(Vector3 from)
        {
            if (TrainingCourse.Get(TrainingSession.Chapter, TrainingSession.Exercise).Task == CourseTask.Reinforcement)
            {
                Viewport.FrameTrainingArea(new Vector3(-2.5f, 0.5f, 0), 8, 8.5f);
                return;
            }
            var far = (Vector3)(Vector2)TrainingArena.WaypointB;
            if (arena.HasDestination)
                far = (Vector2)arena.Destination;
            else if (Position(arena.Enemy, out var opponent)) far = opponent;
            else if (Position(arena.Ally, out var partner)) far = partner;
            var center = (from + far) * 0.5f;
            Viewport.FrameTrainingArea(center, Mathf.Max(8, Mathf.Abs(from.x - far.x) * 0.5f + 4),
                Mathf.Max(5.5f, Mathf.Abs(from.y - far.y) * 0.5f + 4));
        }
    }
}

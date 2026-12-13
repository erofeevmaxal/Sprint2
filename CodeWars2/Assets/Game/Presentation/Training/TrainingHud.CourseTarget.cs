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
            label = RobotLessonRoles.Name(lesson.Robot);
            if (lastPhase == Phase.Role) return MarkRoleResult(lesson.Task, out point, out label);
            if (lastPhase == Phase.Deploy) return true;
            if (lastPhase is Phase.Passed or Phase.Retry or Phase.Loading) return false;

            if (lastPhase == Phase.Assign)
            {
                label = "Сюда программу";
                return Position(arena.Shooter, out point);
            }
            if (lesson.Task == CourseTask.Waypoint && lastPhase == Phase.Edit)
            {
                point = (Vector2)TrainingArena.WaypointA;
                label = "Поставь метку";
                return true;
            }
            if (lesson.Task == CourseTask.RangeGate && lastPhase is Phase.Contact or Phase.Observe or Phase.Inspect)
            {
                if (!Position(arena.Enemy, out point) || !Position(arena.Shooter, out var student)) return false;
                label = $"До врага {Vector3.Distance(student, point):0.0} кл.";
                return true;
            }
            if (lesson.Task == CourseTask.TankShield && lastPhase == Phase.Contact)
            {
                label = "Лобовой выстрел";
                return Position(arena.Enemy, out point);
            }
            if (lastPhase != Phase.Observe && !(lastPhase == Phase.Inspect &&
                lesson.Task is (CourseTask.ReserveShot or CourseTask.FiringPosition))) return false;
            switch (lesson.Task)
            {
                case CourseTask.ReserveShot:
                    label = "Тяжёлый";
                    return Position(arena.Shooter, out point);
                case CourseTask.FiringPosition:
                    label = "Синяя позиция А";
                    point = (Vector2)(arena.HasDestination ? arena.Destination : TrainingArena.WaypointA);
                    return true;
                case CourseTask.Escort:
                    label = "Напарник";
                    return Position(arena.Ally, out point);
                case CourseTask.Retreat:
                case CourseTask.Ram:
                    label = "Соперник";
                    return Position(arena.Enemy, out point);
                case CourseTask.PatrolDefense when Position(arena.Enemy, out point):
                    label = "Соперник";
                    return true;
                case CourseTask.TankShield:
                    label = "Щит";
                    return Position(arena.Shooter, out point);
            }
            if (arena.HasDestination)
            {
                point = (Vector2)arena.Destination;
                label = "Точка маршрута";
                return true;
            }
            return false;
        }

        private void FrameCourse(Vector3 from)
        {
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

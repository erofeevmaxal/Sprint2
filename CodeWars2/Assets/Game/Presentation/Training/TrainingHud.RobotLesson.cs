using Sprint2.Arena.Cells;
using Sprint2.Programming.Rules;
using UnityEngine;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private int roleChoice = -1;

        private bool NeedsRoleDecision(CourseTask task)
        {
            var decision = RobotLessonRoles.Debrief(task);
            return decision.HasValue && roleChoice != decision.Value.Correct;
        }

        private string RoleEvidence(CourseTask task) => task switch
        {
            CourseTask.Ram => $"Таран сдвинул соперника на {arena.RoleMeasure:0.0} кл.",
            CourseTask.TankShield => $"Лоб выдержал удар. Попадание сбоку сняло {arena.RoleMeasure:0} здоровья.",
            CourseTask.HeavySplash => $"Площадь одного попадания — {arena.RoleMeasure:0} кл.",
            CourseTask.SprayFan => $"Рядов с попаданиями за один залп — {arena.RoleMeasure:0}.",
            CourseTask.FiringPosition => "На красной земле выстрел пропущен. С синей позиции цель получила два попадания.",
            _ => ""
        };

        private void ShowRoleDecision(CourseExercise lesson, CoursePrediction decision, string progress, float fraction)
        {
            bool correct = roleChoice == decision.Correct;
            DisplayAnswers(!correct, decision.First, decision.Second);
            string detail = correct ? decision.Outcome : roleChoice < 0
                ? RoleEvidence(lesson.Task) + "\n" + decision.Question
                : RoleCorrection(lesson.Task) + "\n" + decision.Question;
            var action = correct ? (PracticeIsNext ? "Пробная партия" : "Дальше") : null;
            string title = correct
                ? $"{RobotLessonRoles.Name(lesson.Robot)} · {PracticeTactics.Name(lesson.Robot)}"
                : RobotLessonRoles.Name(lesson.Robot) + " в матче";
            RenderCard(title, detail, progress, fraction, action);
        }

        private static string RoleCorrection(CourseTask task) => task switch
        {
            CourseTask.FiringPosition => "На чужой краске орудие пропускает команду.",
            CourseTask.TankShield => "Борт получил урон. Щит закрывает переднюю часть корпуса.",
            CourseTask.HeavySplash => "Взрыв красит и соседей. У одинокой красной клетки они уже синие.",
            CourseTask.SprayFan => "В тесном проходе боковые снаряды упрутся в преграды.",
            CourseTask.Ram => "Толкатель сдвигает цель корпусом. Ему нужен контакт с целью.",
            _ => ""
        };

        private bool MarkRoleResult(CourseTask task, out Vector3 point, out string label)
        {
            point = default;
            label = null;
            switch (task)
            {
                case CourseTask.Ram:
                    label = "После тарана";
                    return Position(arena.Enemy, out point);
                case CourseTask.TankShield:
                    label = "Борт Танка";
                    return Position(arena.Shooter, out point);
                case CourseTask.HeavySplash:
                case CourseTask.SprayFan:
                    label = task == CourseTask.HeavySplash ? "Область попадания" : "След залпа";
                    point = (Vector2)CellCoordinates.Center(arena.RoleImpact);
                    return true;
                case CourseTask.FiringPosition:
                    label = "Огневая позиция";
                    return Position(arena.Shooter, out point);
                default: return false;
            }
        }
    }
}

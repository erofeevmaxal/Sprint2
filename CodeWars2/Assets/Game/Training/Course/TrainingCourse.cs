using Sprint2.Robots.Shooting;
using static Sprint2.Training.CourseTask;

namespace Sprint2.Training
{
    public enum CourseTask
    {
        Foundation, Waypoint, Patrol, Guard, Escort, Retreat, Ram, ScoutHome, ScoutEnemy, ScoutAll, TankShield, HeavySplash, SprayFan, TerritoryClock, PatrolDefense,
        RangeGate, ReserveShot, FiringPosition, PracticeMatch
    }

    public sealed class CourseExercise
    {
        public readonly CourseTask Task;
        public readonly RobotKind Robot;
        public readonly string Title, Goal, Result;

        internal CourseExercise(CourseTask task, RobotKind robot, string title, string goal, string result)
        {
            Task = task;
            Robot = robot;
            Title = title;
            Goal = goal;
            Result = result;
        }
    }

    public static class TrainingCourse
    {
        private static readonly CourseExercise[][] Chapters =
        {
            new[]
            {
                new CourseExercise(Foundation, RobotKind.Common, "Первый матч",
                    "Разруши красную базу.",
                    "Красная база разрушена.")
            },
            new[]
            {
                new CourseExercise(Waypoint, RobotKind.Common, "Поставь свою метку",
                    "Доведи робота до отмеченной клетки.",
                    "Робот остановился у твоей метки."),
                new CourseExercise(Patrol, RobotKind.Tank, "Остановка на маршруте",
                    "Проедь через А к Б. Подожди в Б две секунды.",
                    "Танк дошёл до Б и выждал две секунды."),
                new CourseExercise(Guard, RobotKind.Tank, "Почини порядок правил",
                    "Проверь, остановится ли патруль у поста А.",
                    "На этот раз Танк остановился у поста.")
            },
            new[]
            {
                new CourseExercise(Escort, RobotKind.Big, "Подойди к союзнику",
                    "Заметь союзника в пяти клетках. Остановись в двух от него.",
                    "Робот подошёл к союзнику и оставил две клетки между ними."),
                new CourseExercise(Retreat, RobotKind.Spray, "Разорви дистанцию",
                    "Заметь врага в шести клетках. Отступи на пять.",
                    "Между роботом и соперником теперь пять клеток."),
                new CourseExercise(Ram, RobotKind.Push, "Толкатель · освободи проход",
                    "Освободи полосу. Направь Толкателя в красного робота.",
                    "Толкатель сдвинул красного робота.")
            },
            new[]
            {
                new CourseExercise(ScoutHome, RobotKind.Common, "Разведай свою сторону",
                    "Пусть разведчик сам выберет точку на синей земле.",
                    "Разведчик достиг выбранной им синей клетки."),
                new CourseExercise(ScoutEnemy, RobotKind.Tank, "Разведай чужую сторону",
                    "Отправь Танк на разведку красной территории.",
                    "Танк достиг цели на красной стороне."),
                new CourseExercise(ScoutAll, RobotKind.Spray, "Исследуй обе стороны",
                    "Посети и синюю, и красную землю одной программой.",
                    "Один приказ отправил разведчика на обе стороны.")
            },
            new[]
            {
                new CourseExercise(TankShield, RobotKind.Tank, "Танк · проложи проход",
                    "Проложи синюю дорожку под огнём. Испытай лобовой щит и борт.",
                    "Танк перекрасил полосу. Щит отбил лобовой выстрел, а борт получил урон."),
                new CourseExercise(HeavySplash, RobotKind.Big, "Тяжёлый · огонь по площади",
                    "Перекрась одним попаданием сразу несколько клеток.",
                    "Один снаряд перекрасил не меньше трёх клеток."),
                new CourseExercise(SprayFan, RobotKind.Spray, "Распылитель · широкий фронт",
                    "Задень разные ряды клеток за один залп.",
                    "Один залп окрасил клетки в разных рядах."),
                new CourseExercise(TerritoryClock, RobotKind.Common, "Выиграй по территории",
                    "К концу отсчёта у синих должно быть больше клеток.",
                    "Время вышло. У синих больше клеток.")
            },
            new[]
            {
                new CourseExercise(PatrolDefense, RobotKind.Big, "Защити маршрут",
                    "Патрулируй от А до Б. Защити маршрут при встрече с врагом.",
                    "Твоя программа провела патруль и атаковала соперника.")
            },
            new[]
            {
                new CourseExercise(RangeGate, RobotKind.Common, "Граница датчика",
                    "Охраняй пост. Открывай огонь, когда враг подойдёт на три клетки.",
                    "Пока враг был вдали, робот ждал. Вблизи он открыл огонь."),
                new CourseExercise(ReserveShot, RobotKind.Big, "Разряженный тяжеловес",
                    "Начни без краски и добейся двух попаданий.",
                    "Перед первым выстрелом робот дождался краски, перед вторым — перезарядки орудия."),
                new CourseExercise(FiringPosition, RobotKind.Common, "Обычный · выбери позицию",
                    "Стартовая клетка станет красной. Доведи Обычного до синей метки А и попади во врага дважды.",
                    "На красной земле выстрел был заблокирован. С синей позиции робот поразил цель.")
            },
            new[]
            {
                new CourseExercise(PracticeMatch, RobotKind.Common, "Пробная партия",
                    "Проведи свою команду к победе.",
                    "Ты выиграл пробную партию.")
            }
        };

        public static int ChapterCount => Chapters.Length;
        public static int ExerciseCount(int chapter) => Chapters[chapter].Length;
        internal static (int chapter, int exercise)? Next(int chapter, int exercise)
        {
            if (exercise + 1 < ExerciseCount(chapter)) return (chapter, exercise + 1);
            if (chapter + 1 < ChapterCount) return (chapter + 1, 0);
            return null;
        }

        public static CourseExercise Get(int chapter, int exercise) => Chapters[chapter][exercise];
    }
}

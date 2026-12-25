using Sprint2.Robots.Shooting;
using static Sprint2.Training.CourseTask;

namespace Sprint2.Training
{
    public enum CourseTask
    {
        Foundation, Waypoint, Patrol, Guard, Escort, Retreat, Ram, ScoutHome, ScoutEnemy, ScoutAll, TankShield, HeavySplash, SprayFan, TerritoryClock, PatrolDefense,
        RangeGate, ReserveShot, FiringPosition, PracticeMatch, Turn, Direct, Signal, Send, Reinforcement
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
                new CourseExercise(Foundation, RobotRoles.Shooter, "Первая победа",
                    "Пробейся к красной базе и разрушь её.",
                    "Красная база разрушена.")
            },
            new[]
            {
                new CourseExercise(Waypoint, RobotRoles.Shooter, "До метки",
                    "Поставь метку и отправь к ней Стрелка.",
                    "Дистанция 0 означает остановку точно на метке."),
                new CourseExercise(Turn, RobotRoles.Shooter, "Поворот и выстрел",
                    "Поверни Стрелка вправо и попади в цель.",
                    "Робот выполняет действия слева направо. Сначала поворот, потом выстрел."),
                new CourseExercise(Direct, RobotRoles.Shooter, "Напролом",
                    "Сдвинь блок, который закрывает путь к А.",
                    "Стрелок поехал прямо к А и сдвинул блок."),
                new CourseExercise(Patrol, RobotRoles.Shooter, "Патруль с остановкой",
                    "Нарисуй путь от А до Б. В конце остановись на две секунды.",
                    "Стрелок сделал паузу в конце маршрута, у Б."),
                new CourseExercise(Guard, RobotRoles.Shooter, "Порядок правил",
                    "Исправь программу так, чтобы Стрелок остановился у А.",
                    "У поста сработало «У метки». До «Всегда» дело не дошло.")
            },
            new[]
            {
                new CourseExercise(Escort, RobotRoles.Shooter, "Держи дистанцию",
                    "Остановись в двух клетках от союзника.",
                    "Стрелок оставил союзнику место для манёвра."),
                new CourseExercise(Retreat, RobotRoles.Shooter, "Отступление",
                    "Держись в пяти клетках от врага.",
                    "Стрелок остановился в пяти клетках от врага."),
                new CourseExercise(Ram, RobotKind.Push, "Толкатель",
                    "Отбрось противника ударом.",
                    "Оглушённый враг не может ни ехать, ни стрелять.")
            },
            new[]
            {
                new CourseExercise(ScoutHome, RobotRoles.Shooter, "Свободное место",
                    "Метка А занята. Найди свободное место в трёх клетках от неё.",
                    "Стрелок сам выбрал, с какой стороны подъехать к А."),
                new CourseExercise(ScoutEnemy, RobotRoles.Shooter, "Полный запас",
                    "Дождись полного запаса краски и открой огонь.",
                    "Стрелок выстрелил, когда шкала краски заполнилась."),
                new CourseExercise(ScoutAll, RobotRoles.Shooter, "Ответный огонь",
                    "Дождись попадания по Стрелку и выстрели в ответ.",
                    "Стрелок видел врага, но ждал первого попадания.")
            },
            new[]
            {
                new CourseExercise(TankShield, RobotRoles.Turtle, "Черепаха",
                    "Отрази выстрел щитом.",
                    "Земля под щитом стала синей. Отражённая пуля осталась красной."),
                new CourseExercise(HeavySplash, RobotRoles.Healer, "Целитель",
                    "Помоги раненому союзнику.",
                    "Сердце восстановило союзнику здоровье. Врага оно ранит."),
                new CourseExercise(SprayFan, RobotRoles.Ram, "Таран",
                    "Сделай рывок и закрась полосу залпом.",
                    "Пули разошлись веером. Вблизи в цель попадёт больше пуль."),
                new CourseExercise(TerritoryClock, RobotRoles.Shooter, "Очки за территорию",
                    "За восемь секунд закрась больше клеток, чем соперник.",
                    "Ты победил по числу клеток. Базу разрушать не пришлось.")
            },
            new[]
            {
                new CourseExercise(Signal, RobotRoles.Shooter, "Принять сигнал",
                    "Отправь Стрелка по координатам от союзника.",
                    "Стрелок доехал до А без метки в своей программе."),
                new CourseExercise(Send, RobotRoles.Shooter, "Передать сигнал",
                    "Передай союзнику координаты точки А.",
                    "По твоему сигналу союзник занял точку А."),
                new CourseExercise(Reinforcement, RobotRoles.Shooter, "Смена на посту",
                    "После гибели защитника вызови на пост А подмогу.",
                    "По сигналу Стрелка резервный робот занял место защитника."),
                new CourseExercise(PatrolDefense, RobotRoles.Shooter, "Патруль под огнём",
                    "Нарисуй путь от А до Б. При встрече с врагом прерви патруль и атакуй.",
                    "Стрелок прервал патруль и поразил противника.")
            },
            new[]
            {
                new CourseExercise(RangeGate, RobotRoles.Shooter, "Граница дозора",
                    "Подпусти врага на три клетки и открой огонь.",
                    "Стрелок видел врага издалека, но выстрелил только вблизи."),
                new CourseExercise(ReserveShot, RobotRoles.Shooter, "Без краски",
                    "У Стрелка нет краски. Дождись пополнения и дай две очереди.",
                    "Стрелок дождался перезарядки и дал вторую очередь."),
                new CourseExercise(FiringPosition, RobotRoles.Shooter, "Выход на позицию",
                    "После запуска уйди с красной краски на синюю и открой огонь.",
                    "На синей клетке Стрелок перешёл ко второму правилу и открыл огонь.")
            },
            new[]
            {
                new CourseExercise(PracticeMatch, RobotRoles.Shooter, "Пробная партия",
                    "Выбери состав и выиграй матч.",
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

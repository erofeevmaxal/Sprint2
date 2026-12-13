using System;
using Sprint2.Robots.Shooting;

namespace Sprint2.Training
{
    public static class RobotLessonRoles
    {
        public static string Name(RobotKind kind) => kind switch
        {
            RobotKind.Common => "Обычный",
            RobotKind.Tank => "Танк",
            RobotKind.Big => "Тяжёлый",
            RobotKind.Spray => "Распылитель",
            RobotKind.Push => "Толкатель",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        // Each choice follows an effect the player has just produced with this chassis.
        internal static CoursePrediction? Debrief(CourseTask task) => task switch
        {
            CourseTask.FiringPosition => new CoursePrediction("Откуда Обычному прикрыть проход частыми выстрелами?",
                "С синей клетки", "С красной клетки", 0,
                "Назначь Обычного в дозор на своей краске. Там он может стрелять сериями."),
            CourseTask.TankShield => new CoursePrediction("Как Танку провести отряд под обстрелом?",
                "Идти боком к пушке", "Развернуть щит к пушке", 1,
                "Разверни Танк лбом к огню. Он прикроет фронт и оставит синюю дорожку для союзников."),
            CourseTask.HeavySplash => new CoursePrediction("Где один выстрел Тяжёлого принесёт больше клеток?",
                "В группе красных клеток", "На одной красной клетке", 0,
                "Тяжёлый перекрасит участок вокруг попадания. Прикрой его, пока орудие заряжается."),
            CourseTask.SprayFan => new CoursePrediction("Где веер Распылителя использует всю ширину залпа?",
                "В узком проходе", "На широкой границе", 1,
                "Поставь Распылителя напротив широкой полосы. Снаряды одного залпа летят по разным линиям."),
            CourseTask.Ram => new CoursePrediction("Как освободить проход Толкателем?",
                "Сблизиться и ударить", "Стрелять издали", 0,
                "Подведи Толкателя вплотную. Рывок сдвигает робота или заряженную стену по направлению удара."),
            _ => null
        };
    }
}

using System;
using Sprint2.Robots.Shooting;

namespace Sprint2.Training
{
    public static class RobotLessonRoles
    {
        public static string Name(RobotKind kind) => kind switch
        {
            RobotRoles.Shooter => "Стрелок",
            RobotRoles.Turtle => "Черепаха",
            RobotRoles.Healer => "Целитель",
            RobotRoles.Ram => "Таран",
            RobotKind.Push => "Толкатель",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }
}

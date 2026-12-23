using System;
using Sprint2.Robots.Shooting;
using static Sprint2.Programming.Rules.BlockKind;

namespace Sprint2.Programming.Rules
{
    internal static class PracticeTactics
    {
        internal static readonly RobotKind[] Kinds = (RobotKind[])Enum.GetValues(typeof(RobotKind));

        internal static string Name(RobotKind kind) => kind switch
        {
            RobotRoles.Shooter => "Держать линию",
            RobotRoles.Turtle => "Под прикрытием",
            RobotRoles.Healer => "Помощь рядом",
            RobotRoles.Ram => "Удар и отход",
            RobotKind.Push => "Сдвинуть блок",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        internal static string FieldTip(RobotKind kind) => kind switch
        {
            RobotRoles.Shooter => "Стрелок бьёт вперёд. Если видит врага в пределах девяти клеток, переключается на него.",
            RobotRoles.Turtle => "Щит красит круг и отражает пули. Пока он держится, Черепаха едет вперёд.",
            RobotRoles.Healer => "Поставь за союзником. Если тот ранен, Целитель направит сердца в него. Иначе стреляет вперёд.",
            RobotRoles.Ram => "Поставь у прохода. Увидев врага в пределах семи клеток, Таран рванёт к нему, даст залп и отойдёт.",
            RobotKind.Push => "Поставь вплотную к синему блоку. Толкатель сдвинет его, и за блоком останется синяя полоса.",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        internal static RuleProgram Create(RobotKind kind)
        {
            var program = new RuleProgram { Name = Name(kind) };
            var forward = new RuleBlock(Shoot) { Target = RuleTarget.Forward };
            var aimed = new RuleBlock(Shoot) { Target = RuleTarget.Condition };
            var fallback = new RuleBlock(Always);
            switch (kind)
            {
                case RobotRoles.Shooter:
                    Row(NearEnemy(9), aimed);
                    Row(fallback, forward);
                    break;
                case RobotRoles.Turtle:
                    // A five-second shield covers four seconds of travel. Wait before spending the next charge.
                    Row(fallback, forward, new RuleBlock(Move) { Target = RuleTarget.Forward, Amount = 4, WholePath = true },
                        new RuleBlock(Wait));
                    break;
                case RobotRoles.Healer:
                    Row(new RuleBlock(Health) { Target = RuleTarget.Ally, Amount = 7, HealthSixths = 6 }, aimed);
                    Row(fallback, forward);
                    break;
                case RobotRoles.Ram:
                    Row(NearEnemy(7), aimed, new RuleBlock(Retreat) { Target = RuleTarget.Condition, Amount = 5 });
                    Row(fallback, new RuleBlock(Wait));
                    break;
                case RobotKind.Push:
                    Row(fallback, forward, new RuleBlock(Wait));
                    break;
            }
            return program;

            void Row(RuleBlock test, params RuleBlock[] actions)
            {
                var line = new RuleLine { Test = test };
                line.Actions.AddRange(actions);
                program.Lines.Add(line);
            }
        }

        private static RuleBlock NearEnemy(int cells) =>
            new RuleBlock(Enemy) { Target = RuleTarget.Enemy, Amount = cells };
    }
}

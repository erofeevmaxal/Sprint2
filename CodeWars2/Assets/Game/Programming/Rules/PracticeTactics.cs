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
            RobotKind.Common => "Дозор",
            RobotKind.Tank => "Захват территории",
            RobotKind.Big => "Огневая поддержка",
            RobotKind.Spray => "Веерная оборона",
            RobotKind.Push => "Таран",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        internal static string FieldTip(RobotKind kind) => kind switch
        {
            RobotKind.Common => "Поставь на синей земле у границы. Дозорный обходит свою сторону и открывает огонь, когда видит врага.",
            RobotKind.Tank => "Начни у границы, разверни щит к врагу. Танк оставляет синюю дорожку на красной земле.",
            RobotKind.Big => "Разверни к красной полосе. Посмотри, сколько соседних клеток перекрасит одно попадание.",
            RobotKind.Spray => "Выбери открытое место для веера. Когда враг подойдёт, Распылитель даст залп и отойдёт.",
            RobotKind.Push => "Поставь перед окрашенным блоком. По команде «Стрелять» Толкатель сдвинет блок, оставляя цветной след.",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        internal static RuleProgram Create(RobotKind kind)
        {
            var program = new RuleProgram { Name = Name(kind) };
            var forward = new RuleBlock(Shoot) { Target = RuleTarget.Forward };
            var aimed = new RuleBlock(Shoot) { Target = RuleTarget.Condition };
            var seen = new RuleBlock(Enemy);
            var fallback = new RuleBlock(Always);
            switch (kind)
            {
                case RobotKind.Common:
                    Row(seen, aimed);
                    Row(fallback, new RuleBlock(Explore) { Area = ExploreArea.Own });
                    break;
                case RobotKind.Tank:
                    Row(NearEnemy(3), aimed);
                    Row(fallback, new RuleBlock(Explore) { Area = ExploreArea.Enemy });
                    break;
                case RobotKind.Big:
                    Row(seen, aimed);
                    Row(fallback, forward);
                    break;
                case RobotKind.Spray:
                    Row(NearEnemy(5), aimed, new RuleBlock(Retreat) { Target = RuleTarget.Condition, Amount = 4 });
                    Row(fallback, forward);
                    break;
                case RobotKind.Push:
                    Row(NearEnemy(5), new RuleBlock(Move) { Target = RuleTarget.Condition, Amount = 2 }, aimed);
                    Row(fallback, forward);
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
            new RuleBlock(Nearby) { Target = RuleTarget.Enemy, Amount = cells };
    }
}

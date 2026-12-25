using System.Collections.Generic;
using Sprint2.Programming.Rules;
using static Sprint2.Programming.Rules.BlockKind;
using static Sprint2.Training.WorkshopPart;

namespace Sprint2.Training
{
    internal static class WorkshopPlans
    {
        private static WorkshopStep Line(int row, string text) => new(Row, row, -1, 0, text);
        private static WorkshopStep When(int row, BlockKind kind, string text) => new(Kind, row, -1, (int)kind, text);
        private static WorkshopStep Do(int row, int col, BlockKind kind, string text) => new(Kind, row, col, (int)kind, text);
        private static WorkshopStep Aim(int row, int col, RuleTarget target, string text) => new(Target, row, col, (int)target, text);
        private static WorkshopStep Pin(int row, int col, string text, int marker = 0) => new(Marker, row, col, marker, text);
        private static WorkshopStep Number(int row, int col, int count, string text) => new(Amount, row, col, count, text);
        private static WorkshopStep First(BlockKind test, string text) => new(Priority, 0, -1, (int)test, text);
        private static WorkshopStep Set(WorkshopPart part, int row, int col, string text) => new(part, row, col, 0, text);

        // Already-correct settings need no prompt. They still guide recovery if the player changes one.
        private static WorkshopStep Position(int row) => Set(MoveTo, row, 0, "В поле «Направление» выбери «К позиции или объекту».");
        private static WorkshopStep AtA(int row) => Pin(row, 0, "В поле «Куда» выбери «Позиция А».");
        private static WorkshopStep ToCenter(int row) => Number(row, 0, 0, "Задай дистанцию 0 клеток, чтобы доехать точно до цели.");
        private static WorkshopStep SeeEnemy() => Aim(0, -1, RuleTarget.Enemy, "В поле «Кого» выбери «Чужой робот».");
        private static WorkshopStep Within() => Set(AtMost, 0, -1, "В поле «Дистанция» выбери «Не более чем».");
        private static WorkshopStep SightShot() => Aim(0, 0, RuleTarget.Enemy, "В поле «Куда» выбери «Увиденный».");
        private static WorkshopStep Draw(int row) => Set(Route, row, 0, "Открой «Путь» и выбери «+ Нарисовать путь».");
        private static WorkshopStep Hold() => Do(1, 0, Wait, "Добавь «Ждать» во вторую строку.");

        internal static readonly WorkshopStep[] FirstShot =
        {
            Line(0, "Одна строка — одно правило. Нажми «+», чтобы добавить строку."),
            When(0, Always, "После «если» выбери условие «Всегда»."),
            Do(0, 0, Shoot, "После «то» выбери действие «Стрелять»."),
            Aim(0, 0, RuleTarget.Forward, "В поле «Куда» выбери «Вперёд».")
        };

        internal static readonly WorkshopStep[] Rescue =
        {
            Line(0, "В программе «2» нажми «+», чтобы добавить правило."),
            When(0, Always, "Выбери «Всегда», чтобы уехать сразу."),
            Do(0, 0, Move, "После «то» добавь «Ехать»."),
            Pin(0, 0, "В поле «Направление» выбери «Позиция Укрытие».", 2)
        };

        internal static WorkshopStep[] EnemyRule(bool alreadyFirst) => alreadyFirst ? EnemyFirst : EnemyLast;
        private static readonly WorkshopStep[] EnemyLast = Interception(1);
        private static readonly WorkshopStep[] EnemyFirst = Interception(0);
        private static WorkshopStep[] Interception(int n) => new[]
        {
            Line(1, "Нажми «+» под первой строкой."),
            When(n, Enemy, "Выбери «Вижу». Это правило сработает, когда появится враг."),
            Do(n, 0, Shoot, "После «то» добавь «Стрелять»."),
            Aim(n, 0, RuleTarget.Condition, "В поле «Куда» выбери «Увиденный». Стрелок прицелится во врага."),
            First(Enemy, "Перетащи «Вижу» выше «Всегда». Тяни за номер строки.")
        };

        private static readonly WorkshopStep[] PointRoute =
        {
            Line(0, "Нажми «+», чтобы добавить правило движения."),
            When(0, Always, "Чтобы тронуться сразу, выбери «Всегда»."),
            Do(0, 0, Move, "После «то» добавь «Ехать»."),
            Position(0),
            Pin(0, 0, "Открой «Куда» и выбери «+ Позиция на карте»."),
            ToCenter(0)
        };

        private static readonly WorkshopStep[] TurnAndFire =
        {
            Line(0, "Нажми «+». Поворот и выстрел будут в одной строке."),
            When(0, Always, "Начни с «Всегда»."),
            Do(0, 0, Turn, "Первым действием выбери «Повернуться»."),
            Aim(0, 0, RuleTarget.Direction, "В поле «Куда» выбери «Конкретное направление»."),
            Set(Absolute, 0, 0, "В поле «Режим» выбери «Абсолютный поворот»."),
            Set(FaceRight, 0, 0, "Открой «Направление» и нажми стрелку вправо."),
            Do(0, 1, Shoot, "Нажми «+» справа от поворота и выбери «Стрелять»."),
            Aim(0, 1, RuleTarget.Forward, "Выбери «Вперёд». Стрелок уже будет смотреть вправо.")
        };

        private static readonly WorkshopStep[] PushBlock =
        {
            Line(0, "Добавь строку для движения к А."),
            When(0, Always, "Выбери «Всегда», чтобы продолжать толкать блок."),
            Do(0, 0, Move, "Добавь «Ехать». Метка А за блоком."),
            Position(0), AtA(0), ToCenter(0),
            Set(Straight, 0, 0, "Чтобы не объезжать блок, в поле «Способ» выбери «Напролом».")
        };

        private static readonly WorkshopStep[] PatrolRoute =
        {
            Line(0, "Добавь строку для патруля."),
            When(0, Always, "Выбери «Всегда», чтобы повторять маршрут."),
            Do(0, 0, Move, "Добавь «Ехать»."),
            Aim(0, 0, RuleTarget.Path, "В поле «Направление» выбери «По пути»."),
            Draw(0),
            Do(0, 1, Wait, "Нажми «+» справа от «Ехать» и выбери «Ждать»."),
            Number(0, 1, 2, "Задай паузу в две секунды у Б.")
        };

        internal static readonly WorkshopStep[] RebuildGuard =
        {
            Line(0, "Добавь строку для остановки."),
            When(0, AtPoint, "Выбери условие «У метки»."),
            Pin(0, -1, "В поле «Метка» выбери «Позиция А»."),
            Number(0, -1, 1, "Задай радиус в одну клетку."),
            Do(0, 0, Stop, "Чтобы остаться на посту, добавь «Стоп»."),
            Line(1, "Добавь вторую строку для движения."),
            When(1, Always, "Во второй строке выбери «Всегда»."),
            Do(1, 0, Move, "Добавь «Ехать», чтобы добраться до поста."),
            Position(1), AtA(1), ToCenter(1),
            Set(Interruptible, 1, 0, "Выбери «Пока условие», чтобы проверять метку на ходу.")
        };

        private static readonly WorkshopStep[] FixGuard =
        {
            First(AtPoint, "Перетащи «У метки» выше «Всегда». Тяни за номер строки.")
        };

        private static readonly WorkshopStep[] Escort =
        {
            Line(0, "Добавь строку для сопровождения."),
            When(0, Enemy, "Выбери «Вижу». Так можно искать и союзников."),
            Aim(0, -1, RuleTarget.Ally, "В поле «Кого» выбери «Свой робот»."),
            Within(), Number(0, -1, 5, "Поставь радиус 5 клеток."),
            Do(0, 0, Move, "Добавь «Ехать», чтобы подъехать к союзнику."),
            Position(0),
            Aim(0, 0, RuleTarget.Ally, "В поле «Куда» выбери «Увиденный»."),
            Number(0, 0, 2, "Задай дистанцию 2 клетки, чтобы оставить место союзнику."),
            Line(1, "Добавь вторую строку на случай, если союзника не видно."),
            When(1, Always, "В нижней строке выбери «Всегда»."),
            Hold()
        };

        internal static readonly WorkshopStep[] RaiseSensor =
        {
            First(Enemy, "Перетащи «Вижу» выше «Всегда». Тяни за номер строки.")
        };

        private static readonly WorkshopStep[] KeepDistance =
        {
            Line(0, "Добавь правило для отступления."),
            When(0, Enemy, "Выбери «Вижу», чтобы следить за врагом."),
            SeeEnemy(), Within(),
            Number(0, -1, 6, "Поставь радиус 6 клеток."),
            Do(0, 0, Retreat, "Добавь действие «Отступать»."),
            Aim(0, 0, RuleTarget.Enemy, "В поле «Откуда» выбери «Увиденный»."),
            Number(0, 0, 5, "Задай дистанцию 5 клеток до врага."),
            Line(1, "Добавь вторую строку на случай, если врага не видно."),
            When(1, Always, "Во второй строке выбери «Всегда»."),
            Hold()
        };

        private static readonly WorkshopStep[] RamEnemy =
        {
            Line(0, "Добавь строку для толчка."),
            When(0, Enemy, "Выбери «Вижу», чтобы найти цель для толчка."),
            SeeEnemy(), Number(0, -1, 0, "В поле «Радиус» выбери «Без ограничения»."),
            Do(0, 0, Shoot, "Добавь «Стрелять». Толкатель ударит врага."),
            SightShot()
        };

        private static readonly WorkshopStep[] FreeSpace =
        {
            Line(0, "Добавь правило для поиска свободного места."),
            When(0, Always, "Чтобы начать поиск сразу, выбери «Всегда»."),
            Do(0, 0, Move, "Добавь «Ехать»."),
            Set(NearbySpace, 0, 0, "В поле «Направление» выбери «Свободное место рядом»."),
            Pin(0, 0, "В поле «Вокруг» выбери «Позиция А»."),
            Number(0, 0, 3, "Задай дистанцию 3 клетки от А.")
        };

        private static readonly WorkshopStep[] FullReserve =
        {
            Line(0, "Добавь строку для стрельбы."),
            When(0, Paint, "Выбери условие «Запас краски»."),
            Set(FullPaint, 0, -1, "В поле «Краска» выбери «Полный запас»."),
            Do(0, 0, Shoot, "Добавь «Стрелять»."),
            Aim(0, 0, RuleTarget.Forward, "В поле «Куда» выбери «Вперёд».")
        };

        private static readonly WorkshopStep[] ReturnFire =
        {
            Line(0, "Добавь строку для ответного огня."),
            When(0, Damaged, "Выбери условие «Получил урон»."),
            Aim(0, -1, RuleTarget.Ally, "В поле «Кто» выбери «Свой»."),
            Number(0, -1, 0, "В поле «Где» выбери «Где угодно»."),
            Do(0, 0, Shoot, "Добавь «Стрелять»."),
            Aim(0, 0, RuleTarget.Enemy, "В поле «Куда» выбери «Ближайший враг».")
        };

        private static WorkshopStep[] Fire(string text) => new[]
        {
            Line(0, "Нажми «+», чтобы добавить правило."),
            When(0, Always, "Выбери «Всегда», чтобы повторять действие."),
            Do(0, 0, Shoot, text),
            Aim(0, 0, RuleTarget.Forward, "В поле «Куда» выбери «Вперёд».")
        };
        private static readonly WorkshopStep[] Shield = Fire("Добавь «Стрелять». Так Черепаха включает щит.");
        private static readonly WorkshopStep[] Dash = Fire("Добавь «Стрелять». Таран рванёт вперёд и даст залп.");
        private static readonly WorkshopStep[] Clock = Fire("Добавь «Стрелять», чтобы закрасить полосу.");

        private static readonly WorkshopStep[] Heal =
        {
            Line(0, "Добавь правило для Целителя."),
            When(0, Health, "Выбери условие «Здоровье»."),
            Aim(0, -1, RuleTarget.Ally, "В поле «Кто» выбери «Союзник»."),
            Set(HealthBelow, 0, -1, "В поле «Здоровье» выбери «Меньше»."),
            new(Fraction, 0, -1, 4, "В поле «Доля» выбери 2/3."),
            Number(0, -1, 0, "В поле «Где» выбери «Где угодно»."),
            Do(0, 0, Shoot, "Добавь «Стрелять». Сердце полетит к раненому союзнику."),
            Aim(0, 0, RuleTarget.Condition, "В поле «Куда» выбери «Робот из условия».")
        };

        private static readonly WorkshopStep[] Receive =
        {
            Line(0, "Добавь правило для приёма зелёного сигнала."),
            When(0, Signal, "Выбери условие «Сигнал»."),
            Set(Green, 0, -1, "Нажми зелёный квадрат, второй слева."),
            Set(SignalOn, 0, -1, "В поле «Состояние» выбери «Горит»."),
            Do(0, 0, Move, "Добавь «Ехать». Цель укажет союзник."),
            Position(0),
            Aim(0, 0, RuleTarget.Signal, "В поле «Куда» выбери «Цель из сигнала»."),
            ToCenter(0)
        };

        private static readonly WorkshopStep[] Transmit =
        {
            Line(0, "Добавь строку для отправки координат."),
            When(0, Always, "Отправь сигнал сразу. Выбери «Всегда»."),
            Do(0, 0, SendSignal, "Добавь действие «Дать сигнал»."),
            Set(Green, 0, 0, "Напарник ждёт зелёный сигнал. Нажми второй квадрат слева."),
            Set(SignalOn, 0, 0, "В поле «Режим» выбери «Включить»."),
            Pin(0, 0, "В поле «Данные» выбери «Позиция А».")
        };

        // Both orders are legal in the match. Adding a second test to a non-signal
        // condition automatically places the signal, whereas the reverse order opens a menu.
        private static readonly WorkshopStep[] LossFirst = Reinforce(false);
        private static readonly WorkshopStep[] ChannelFirst = Reinforce(true);
        private static WorkshopStep[] Reinforce(bool signalFirst)
        {
            WorkshopStep[] Loss(int column) => new[]
            {
                new WorkshopStep(Kind, 0, column, (int)Died, "Выбери условие «Робот умер»."),
                Aim(0, column, RuleTarget.Ally, "В поле «Кто» выбери «Свой»."),
                Number(0, column, 0, "В поле «Где» выбери «Где угодно».")
            };
            WorkshopStep[] Channel(int column) => new[]
            {
                new WorkshopStep(Kind, 0, column, (int)Signal, "Выбери условие «Сигнал»."),
                Set(Green, 0, column, "Нажми зелёный квадрат, второй слева."),
                Set(SignalOff, 0, column, "В поле «Состояние» выбери «Выключен».")
            };

            var plan = new List<WorkshopStep> { Line(0, "Добавь строку с двумя условиями. Оба должны сработать.") };
            plan.AddRange(signalFirst ? Channel(-1) : Loss(-1));
            plan.AddRange(signalFirst ? Loss(WorkshopStep.SecondTest) : Channel(WorkshopStep.SecondTest));
            plan.Add(Do(0, 0, SendSignal, "Добавь «Дать сигнал», чтобы вызвать подмогу."));
            plan.Add(Set(Green, 0, 0, "Для вызова выбери тот же зелёный цвет."));
            plan.Add(Set(SignalOn, 0, 0, "В поле «Режим» выбери «Включить»."));
            plan.Add(Pin(0, 0, "В поле «Данные» выбери «Позиция А»."));
            return plan.ToArray();
        }

        private static readonly WorkshopStep[] Defense =
        {
            Line(0, "Сначала добавь строку для атаки."),
            When(0, Enemy, "Выбери «Вижу», чтобы заметить врага на маршруте."),
            SeeEnemy(), Number(0, -1, 0, "В поле «Радиус» выбери «Без ограничения»."),
            Do(0, 0, Shoot, "Добавь «Стрелять» по обнаруженному врагу."),
            SightShot(),
            Line(1, "Добавь вторую строку для патруля."),
            When(1, Always, "Выбери «Всегда». Патруль продолжится, когда врага не видно."),
            Do(1, 0, Move, "Добавь «Ехать», чтобы начать патруль."),
            Aim(1, 0, RuleTarget.Path, "В поле «Направление» выбери «По пути»."),
            Draw(1),
            Set(Interruptible, 1, 0, "Выбери «Пока условие», чтобы Стрелок мог прервать патруль.")
        };

        private static readonly WorkshopStep[] RangeGate =
        {
            Line(0, "Добавь правило для ближнего боя."),
            When(0, Enemy, "Выбери «Вижу», чтобы задать радиус обзора."),
            SeeEnemy(), Within(),
            Number(0, -1, 3, "Поставь радиус 3 клетки."),
            Do(0, 0, Shoot, "Добавь «Стрелять» по обнаруженному врагу."),
            SightShot(),
            Line(1, "Добавь строку на случай, если враг далеко."),
            When(1, Always, "Во второй строке выбери «Всегда»."),
            Hold()
        };

        private static readonly WorkshopStep[] ReserveShot =
        {
            Line(0, "Добавь правило для стрельбы."),
            When(0, Always, "Выбери «Всегда», чтобы повторять выстрелы."),
            Do(0, 0, Shoot, "Добавь «Стрелять»."),
            Aim(0, 0, RuleTarget.Enemy, "В поле «Куда» выбери «Ближайший враг»."),
            Set(Recharge, 0, 0, "В поле «Режим» выбери «Дождаться перезарядки».")
        };

        private static readonly WorkshopStep[] FiringPosition =
        {
            Line(0, "Добавь строку для выхода с красной территории."),
            When(0, Zone, "Выбери «Зона», чтобы проверить цвет под роботом."),
            Set(Foreign, 0, -1, "В поле «Зона» выбери «Чужая»."),
            Do(0, 0, Move, "Добавь «Ехать». Метка А на синей краске."),
            Position(0), AtA(0), ToCenter(0),
            Line(1, "Добавь вторую строку для атаки."),
            When(1, Always, "Выбери «Всегда». На синей краске первое правило уже не сработает."),
            Do(1, 0, Shoot, "Добавь «Стрелять»."),
            Aim(1, 0, RuleTarget.Enemy, "В поле «Куда» выбери «Ближайший враг».")
        };

        internal static WorkshopStep[] For(CourseTask task, RuleProgram draft) => task switch
        {
            CourseTask.Waypoint => PointRoute, CourseTask.Turn => TurnAndFire, CourseTask.Direct => PushBlock,
            CourseTask.Patrol => PatrolRoute, CourseTask.Guard => FixGuard,
            CourseTask.Escort => Escort, CourseTask.Retreat => KeepDistance, CourseTask.Ram => RamEnemy,
            CourseTask.ScoutHome => FreeSpace, CourseTask.ScoutEnemy => FullReserve, CourseTask.ScoutAll => ReturnFire,
            CourseTask.TankShield => Shield, CourseTask.HeavySplash => Heal, CourseTask.SprayFan => Dash,
            CourseTask.TerritoryClock => Clock, CourseTask.Signal => Receive, CourseTask.Send => Transmit,
            CourseTask.Reinforcement => draft.Lines.Count > 0 && draft.Lines[0].Test.Kind == Signal ?
                ChannelFirst : LossFirst,
            CourseTask.PatrolDefense => Defense, CourseTask.RangeGate => RangeGate, CourseTask.ReserveShot => ReserveShot,
            CourseTask.FiringPosition => FiringPosition, _ => null
        };
    }
}

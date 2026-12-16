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

        internal static readonly WorkshopStep[] FirstShot =
        {
            Line(0, "Робот ждёт приказа. Нажми «+», чтобы начать программу."),
            When(0, Always, "«Если» задаёт условие. Выбери «Всегда»."),
            Do(0, 0, Shoot, "«То» задаёт действие. Выбери «Стрелять»."),
            Aim(0, 0, RuleTarget.Forward, "Куда стрелять? В поле «Куда» выбери «Вперёд».")
        };

        internal static readonly WorkshopStep[] Rescue =
        {
            Line(0, "Во вкладке 2 собери другой приказ. Добавь строку."),
            When(0, Always, "Возвращаться нужно сразу. Выбери «Всегда»."),
            Do(0, 0, Move, "После «то» добавь «Ехать»."),
            Pin(0, 0, "Для движения выбери позицию «Позиция Укрытие».", 2)
        };

        // The learner appends an exception underneath the existing unconditional fallback, then moves it up.
        internal static WorkshopStep[] EnemyRule(bool alreadyFirst) => alreadyFirst ? EnemyFirst : EnemyLast;
        private static readonly WorkshopStep[] EnemyLast = Interception(1);
        private static readonly WorkshopStep[] EnemyFirst = Interception(0);
        private static WorkshopStep[] Interception(int n) => new[]
        {
            Line(1, "Сохрани старый выстрел. Добавь ещё одну строку."),
            When(n, Enemy, "Новой строке дай условие «Вижу»."),
            Do(n, 0, Shoot, "После «то» добавь «Стрелять»."),
            Aim(n, 0, RuleTarget.Condition, "«Увиденный» — именно тот робот, которого увидел датчик."),
            First(Enemy, "Перетащи строку «Вижу» за номер выше «Всегда».")
        };

        private static readonly WorkshopStep[] PointRoute =
        {
            Line(0, "Добавь строку для маршрута."),
            When(0, Always, "Робот должен ехать сразу. Выбери «Всегда»."),
            Do(0, 0, Move, "Справа от «то» добавь «Ехать»."),
            Pin(0, 0, "Открой «Направление» и выбери «+ Позиция на карте»."),
            Number(0, 0, 0, "Расстояние 0 — доехать до самой метки.")
        };

        private static readonly WorkshopStep[] PatrolRoute =
        {
            Line(0, "Добавь строку для двух последовательных действий."),
            When(0, Always, "Начни маршрут с условия «Всегда»."),
            Do(0, 0, Move, "Первое действие — «Ехать»."),
            Aim(0, 0, RuleTarget.Path, "В поле «Направление» выбери «По пути»."),
            Pin(0, 0, "В поле «От» выбери метку А."),
            new(End, 0, 0, 1, "В поле «До» выбери метку Б."),
            Do(0, 1, Wait, "Нажми «+» справа от патруля. Добавь «Ждать»."),
            Number(0, 1, 2, "Установи 2 секунды. Пауза начнётся после движения.")
        };

        internal static readonly WorkshopStep[] PatrolViaTwoMoves =
        {
            Line(0, "Добавь строку движения."),
            When(0, Always, "Начни маршрут с условия «Всегда»."),
            Do(0, 0, Move, "Первой командой поезжай к А."),
            Pin(0, 0, "Для первой поездки выбери «Позиция А»."),
            Number(0, 0, 0, "Доезжай до центра метки А."),
            Do(0, 1, Move, "В той же строке добавь поездку к Б."),
            Pin(0, 1, "Для второй поездки выбери «Позиция Б».", 1),
            Number(0, 1, 0, "Доезжай до центра метки Б."),
            Do(0, 2, Wait, "После поездки к Б добавь «Ждать»."),
            Number(0, 2, 2, "У второй метки выдержи 2 секунды.")
        };

        internal static readonly WorkshopStep[] RebuildGuard =
        {
            Line(0, "Добавь строку для остановки."),
            When(0, AtPoint, "Сначала проверь, достигнут ли пост."),
            Pin(0, -1, "Укажи метку А в условии."),
            Number(0, -1, 1, "Радиус поста — одна клетка."),
            Do(0, 0, Stop, "На посту выполни «Стоп»."),
            Line(1, "Добавь запасную строку."),
            When(1, Always, "Запасное условие — «Всегда»."),
            Do(1, 0, Move, "Двигайся к посту, пока не достигнешь его."),
            Pin(1, 0, "Укажи метку А для движения."),
            Number(1, 0, 0, "Доезжай до центра метки.")
        };

        private static readonly WorkshopStep[] FixGuard =
        {
            First(AtPoint, "Перетащи строку «У метки» за номер выше «Всегда».")
        };

        private static readonly WorkshopStep[] Escort =
        {
            Line(0, "Начни программу сопровождения с одной строки."),
            When(0, Enemy, "Поставь датчик «Вижу» слева от «то»."),
            Aim(0, -1, RuleTarget.Ally, "Кого искать? В поле «Кого» выбери «Свой робот»."),
            Number(0, -1, 5, "Датчик должен видеть на 5 клеток."),
            Do(0, 0, Move, "Если напарник найден, выполняй «Ехать»."),
            Aim(0, 0, RuleTarget.Ally, "Объект движения — найденный союзник."),
            Number(0, 0, 2, "Остановись за 2 клетки от союзника."),
            Line(1, "Добавь снизу правило на случай, если рядом никого."),
            When(1, Always, "В запасной строке выбери «Всегда»."),
            Do(1, 0, Wait, "Без напарника нужно «Ждать».")
        };

        internal static readonly WorkshopStep[] RaiseSensor =
        {
            First(Enemy, "Перетащи строку «Вижу» за номер выше «Всегда».")
        };

        private static readonly WorkshopStep[] KeepDistance =
        {
            Line(0, "Добавь правило для случая опасности."),
            When(0, Enemy, "Проверяй расстояние условием «Вижу»."),
            Aim(0, -1, RuleTarget.Enemy, "В поле «Кого» укажи «Чужой робот»."),
            Number(0, -1, 6, "Радиус обнаружения — 6 клеток."),
            Do(0, 0, Retreat, "В ответ робот должен «Отступать от»."),
            Aim(0, 0, RuleTarget.Enemy, "Отступай от обнаруженного противника."),
            Number(0, 0, 5, "Безопасная дистанция — 5 клеток."),
            Line(1, "Что делать в безопасности? Добавь запасную строку."),
            When(1, Always, "Для запасной строки выбери «Всегда»."),
            Do(1, 0, Wait, "Добавь «Ждать» в нижнюю строку.")
        };

        private static readonly WorkshopStep[] RamEnemy =
        {
            Line(0, "Добавь строку для толчка."),
            When(0, Enemy, "Для толчка нужна прямая видимость. Выбери «Вижу»."),
            Do(0, 0, Shoot, "Вызови способность Толкателя действием «Стрелять»."),
            Aim(0, 0, RuleTarget.Condition, "Направь толчок в «Увиденный».")
        };

        private static WorkshopStep[] Search(ExploreArea area, string text) => new[]
        {
            Line(0, "Добавь строку разведки."),
            When(0, Always, "Искать новые точки нужно постоянно."),
            Do(0, 0, Explore, "Добавь действие «Исследовать»."),
            new WorkshopStep(Area, 0, 0, (int)area, text)
        };
        private static readonly WorkshopStep[] ScoutHome = Search(ExploreArea.Own, "Область поиска — «Своя территория».");
        private static readonly WorkshopStep[] ScoutEnemy = Search(ExploreArea.Enemy, "Теперь выбери «Чужая территория».");
        private static readonly WorkshopStep[] ScoutAll = Search(ExploreArea.All, "Сними ограничение по цвету. Выбери «Вся карта».");

        private static readonly WorkshopStep[] DriveTank =
        {
            Line(0, "Дай Танку приказ двигаться через полосу."),
            When(0, Always, "Танк должен ехать сразу."),
            Do(0, 0, Move, "Добавь приказ движения."),
            Pin(0, 0, "Выбери «Позиция А»."),
            Number(0, 0, 0, "Доезжай до центра метки. Расстояние — 0.")
        };

        private static WorkshopStep[] Fire(string text) => new[]
        {
            Line(0, text),
            When(0, Always, "Начинай атаку сразу после назначения."),
            Do(0, 0, Shoot, "Вызови способность робота командой «Стрелять»."),
            Aim(0, 0, RuleTarget.Forward, "Укажи направление «Вперёд».")
        };
        private static readonly WorkshopStep[] Heavy = Fire("Напиши правило для тяжёлого снаряда.");
        private static readonly WorkshopStep[] Fan = Fire("Напиши правило для веера снарядов.");
        private static readonly WorkshopStep[] Clock = Fire("Собери приказ для покраски территории.");

        private static readonly WorkshopStep[] RangeGate =
        {
            Line(0, "Собери правило для врага в пределах датчика."),
            When(0, Enemy, "Выбери «Вижу»."),
            Aim(0, -1, RuleTarget.Enemy, "Ищи красного робота."),
            Number(0, -1, 3, "Установи границу в три клетки."),
            Do(0, 0, Shoot, "Внутри радиуса открывай огонь."),
            Aim(0, 0, RuleTarget.Condition, "Укажи обнаруженного врага — «Увиденный»."),
            Line(1, "Добавь правило для пустого периметра."),
            When(1, Always, "Во второй строке выбери «Всегда»."),
            Do(1, 0, Wait, "Пока враг далеко, выбери «Ждать».")
        };

        private static readonly WorkshopStep[] ReserveShot =
        {
            Line(0, "Собери приказ для разряженного Тяжёлого."),
            When(0, Always, "Выстрел должен выполняться при первой возможности."),
            Do(0, 0, Shoot, "Добавь «Стрелять»."),
            Aim(0, 0, RuleTarget.Enemy, "Наведи оружие на ближайшего врага.")
        };

        private static readonly WorkshopStep[] FiringPosition =
        {
            Line(0, "Собери один приказ для двух огневых позиций."),
            When(0, Always, "Выбери «Всегда», чтобы робот повторял строку."),
            Do(0, 0, Shoot, "Сначала попробуй выстрелить."),
            Aim(0, 0, RuleTarget.Enemy, "Выбери объект «Ближайший враг»."),
            Do(0, 1, Move, "В этой же строке добавь «Ехать»."),
            Pin(0, 1, "Укажи синюю позицию — метку А."),
            Number(0, 1, 0, "Доезжай до центра метки.")
        };

        private static readonly WorkshopStep[] Defense =
        {
            new(Challenge, 0, -1, 0, "Организуй патруль между А и Б. При встрече с врагом атакуй.")
        };

        internal static WorkshopStep[] For(CourseTask task) => task switch
        {
            CourseTask.Waypoint => PointRoute, CourseTask.Patrol => PatrolRoute, CourseTask.Guard => FixGuard,
            CourseTask.Escort => Escort, CourseTask.Retreat => KeepDistance, CourseTask.Ram => RamEnemy,
            CourseTask.ScoutHome => ScoutHome, CourseTask.ScoutEnemy => ScoutEnemy, CourseTask.ScoutAll => ScoutAll,
            CourseTask.TankShield => DriveTank, CourseTask.HeavySplash => Heavy, CourseTask.SprayFan => Fan,
            CourseTask.TerritoryClock => Clock, CourseTask.PatrolDefense => Defense,
            CourseTask.RangeGate => RangeGate, CourseTask.ReserveShot => ReserveShot, CourseTask.FiringPosition => FiringPosition, _ => FirstShot
        };
    }
}

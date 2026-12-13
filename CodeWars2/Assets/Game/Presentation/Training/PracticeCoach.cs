using Sprint2.Match;

namespace Sprint2.Training
{
    internal enum PracticeCue
    {
        Place, Assign, Ready, Opening, Contact, Replace, Idle, Shelter, Reinforce,
        Defend, Attack, Paint, Hold, CatchUp, Tie, Endgame, Finished
    }

    internal sealed class PracticeCoach
    {
        private enum Stage { Opening, Contact, Squad, Territory, Endgame }

        private Stage stage;
        private PracticeCue cue = PracticeCue.Opening;
        private double lastChange;
        private bool suggestedReplacement;
        private bool noticedBlueBase, noticedRedBase;

        internal PracticeCue Read(PracticeRound round, RoundResult score, RoundClock clock)
        {
            if (score.Counted) return PracticeCue.Finished;
            if (!round.Started)
            {
                if (round.ReadyToStart) return PracticeCue.Ready;
                return round.BlueAlive > 0 ? PracticeCue.Assign : PracticeCue.Place;
            }

            // Keep a thought on screen long enough to read, even when several events share a frame.
            if (clock.Elapsed - lastChange < 7) return cue;
            if (round.BlueAlive == 0 && stage != Stage.Endgame && !suggestedReplacement)
            {
                suggestedReplacement = true;
                return Show(stage, PracticeCue.Replace, clock.Elapsed);
            }
            if (clock.Remaining <= System.Math.Min(15f, clock.Duration * 0.2f))
            {
                if (stage != Stage.Endgame) return Show(Stage.Endgame, PracticeCue.Endgame, clock.Elapsed);
                return cue;
            }
            if (stage == Stage.Opening && round.RedDeployed > 0)
                return Show(Stage.Contact, PracticeCue.Contact, clock.Elapsed);
            if (stage == Stage.Contact && clock.Elapsed - lastChange >= 10)
                return Show(Stage.Squad, SquadCue(round), clock.Elapsed);
            if (stage == Stage.Squad)
            {
                bool stillNeeded = cue switch
                {
                    PracticeCue.Idle => round.BlueProgrammed < round.BlueAlive,
                    PracticeCue.Shelter => round.BlueOnEnemyPaint,
                    _ => true
                };
                if (!stillNeeded || clock.Elapsed - lastChange >= 12)
                    return Show(Stage.Territory, TerritoryCue(round, score), clock.Elapsed);
            }
            if (stage == Stage.Territory && clock.Elapsed - lastChange >= 10)
            {
                if (round.BlueBaseHealth is > 0 and < 1 && !noticedBlueBase)
                    return Show(stage, PracticeCue.Defend, clock.Elapsed);
                if (round.RedBaseHealth is > 0 and < 1 && !noticedRedBase)
                    return Show(stage, PracticeCue.Attack, clock.Elapsed);
            }
            if (cue == PracticeCue.Replace && round.BlueAlive > 0)
            {
                var next = stage == Stage.Endgame ? PracticeCue.Endgame : stage == Stage.Territory
                    ? TerritoryCue(round, score) : SquadCue(round);
                return Show(stage, next, clock.Elapsed);
            }
            return cue;
        }

        private PracticeCue Show(Stage nextStage, PracticeCue nextCue, double elapsed)
        {
            stage = nextStage;
            cue = nextCue;
            if (cue == PracticeCue.Defend) noticedBlueBase = true;
            if (cue == PracticeCue.Attack) noticedRedBase = true;
            lastChange = elapsed;
            return cue;
        }

        private static PracticeCue SquadCue(PracticeRound round)
        {
            if (round.BlueProgrammed < round.BlueAlive) return PracticeCue.Idle;
            if (round.BlueOnEnemyPaint) return PracticeCue.Shelter;
            return PracticeCue.Reinforce;
        }

        private static PracticeCue TerritoryCue(PracticeRound round, RoundResult score)
        {
            if (round.BlueBaseHealth is > 0 and < 1) return PracticeCue.Defend;
            if (round.RedBaseHealth is > 0 and < 1) return PracticeCue.Attack;
            if (score.BlueCells > round.BlueStartCells) return PracticeCue.Paint;
            if (score.BlueCells == score.RedCells) return PracticeCue.Tie;
            return score.BlueCells > score.RedCells ? PracticeCue.Hold : PracticeCue.CatchUp;
        }

        internal static (string title, string detail) Caption(PracticeCue clue) => clue switch
        {
            PracticeCue.Place => ("Поставь первого робота", "Выбери любого робота и перетащи на синюю клетку. Его программу можно разобрать до начала боя."),
            PracticeCue.Assign => ("Передай роботу программу", "Слева выбери программу с названием типа робота и перетащи на него."),
            PracticeCue.Ready => ("Робот готов", "Разруши красную базу или удержи больше клеток до конца партии. Нажми «Начать партию», когда будешь готов."),
            PracticeCue.Opening => ("Твоя программа в деле", "Посмотри, что делает робот. Чтобы сменить приказ, перетащи на него другую программу."),
            PracticeCue.Contact => ("Соперник вступил в бой", "Найди красного робота. Чтобы твой реагировал на врага, поставь боевое правило выше обычного."),
            PracticeCue.Replace => ("Снова в бой", "Перетащи доступного робота на свою краску и передай ему программу."),
            PracticeCue.Idle => ("Дай приказ подкреплению", "Робот без программы стоит на месте. Перетащи на него вкладку слева."),
            PracticeCue.Shelter => ("Робот зашёл на чужую краску", "Проверь его здоровье. Если он теряет здоровье, задай движение к метке на своей краске."),
            PracticeCue.Reinforce => ("Выбери подкрепление", "Сравни запас эликсира с ценой карточки. Новому роботу тоже понадобится программа."),
            PracticeCue.Defend => ("Синяя база получила урон", "Поставь защитника у своей базы. Дай ему приказ атаковать ближайшего врага."),
            PracticeCue.Attack => ("Красная база получила урон", "Чтобы закончить бой, продолжай попадать в базу. Учитывай дальность своего робота."),
            PracticeCue.Paint => ("Ты расширил территорию", "Продвигай заряженную стену дальше. Клетки за ней приносят очки твоей команде."),
            PracticeCue.Hold => ("Удержи преимущество", "Следи за границей цветов. Защищай полосу, которую соперник перекрашивает."),
            PracticeCue.CatchUp => ("Верни территорию", "Заряди подвижную стену выстрелами и толкни на красные клетки."),
            PracticeCue.Tie => ("Добавь синих клеток", "При равном счёте решает даже одна клетка. Продвинь заряженную стену на чужую сторону."),
            PracticeCue.Endgame => ("Последние секунды", "Если обе базы уцелеют, победит тот, у кого больше клеток. Следи за счётом."),
            _ => ("", "")
        };
    }
}

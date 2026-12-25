using System.Collections.Generic;
using Sprint2.Match;

namespace Sprint2.Training
{
    internal enum PracticeCue
    {
        Place, Assign, Ready, Opening, Contact, Replace, Shelter, Reinforce,
        Defend, Attack, Endgame, Quiet, Finished
    }

    internal sealed class PracticeCoach
    {
        private const double ReadingTime = 8;
        private const double PauseBetweenHints = 3;

        private readonly HashSet<PracticeCue> shown = new();
        private PracticeCue cue = PracticeCue.Quiet;
        private double nextHint = PauseBetweenHints;

        // Leave the field clear after a drop instead of resuming a cut-off hint.
        internal void WatchAction(double now)
        {
            cue = PracticeCue.Quiet;
            nextHint = now + PauseBetweenHints;
        }

        internal PracticeCue Read(PracticeRound round, RoundResult score, RoundClock clock)
        {
            if (score.Counted) return PracticeCue.Finished;
            if (!round.Started)
            {
                if (round.ReadyToStart) return PracticeCue.Ready;
                return round.BlueAlive > 0 ? PracticeCue.Assign : PracticeCue.Place;
            }

            // The match clock stops while the editor is open. Don't spend reading time on pause.
            if (round.BlueAlive == 0) return cue = PracticeCue.Replace;
            if (cue == PracticeCue.Replace) WatchAction(clock.Elapsed);
            if (clock.Elapsed < nextHint)
            {
                // A robot can cross the paint boundary in a single frame. Keep the advice readable.
                if (clock.Elapsed >= nextHint - PauseBetweenHints) cue = PracticeCue.Quiet;
                return cue;
            }

            if (clock.Remaining <= System.Math.Min(15f, clock.Duration * 0.2f))
                return Suggest(PracticeCue.Endgame, clock.Elapsed);
            if (clock.Elapsed < ReadingTime) return Suggest(PracticeCue.Opening, clock.Elapsed);
            if (Available(PracticeCue.Defend, round)) return Suggest(PracticeCue.Defend, clock.Elapsed);
            if (Available(PracticeCue.Shelter, round)) return Suggest(PracticeCue.Shelter, clock.Elapsed);
            if (Available(PracticeCue.Contact, round)) return Suggest(PracticeCue.Contact, clock.Elapsed);
            if (Available(PracticeCue.Attack, round)) return Suggest(PracticeCue.Attack, clock.Elapsed);
            if (clock.Elapsed >= 24 && round.BlueAlive == 1) return Suggest(PracticeCue.Reinforce, clock.Elapsed);
            return PracticeCue.Quiet;
        }

        private bool Available(PracticeCue hint, PracticeRound round) => !shown.Contains(hint) && Relevant(hint, round);

        private static bool Relevant(PracticeCue hint, PracticeRound round) => hint switch
        {
            PracticeCue.Defend => round.BlueBaseHealth is > 0 and < 1,
            PracticeCue.Attack => round.RedBaseHealth is > 0 and < 1,
            PracticeCue.Shelter => round.BlueOnEnemyPaint,
            PracticeCue.Contact => round.RedAlive > 0,
            _ => true
        };

        private PracticeCue Suggest(PracticeCue hint, double now)
        {
            if (!shown.Add(hint)) return PracticeCue.Quiet;
            nextHint = now + ReadingTime + PauseBetweenHints;
            return cue = hint;
        }

        internal static string Hint(PracticeCue clue) => clue switch
        {
            PracticeCue.Opening => "Нажми на вкладку программы, чтобы изменить её. Бой встанет на паузу.",
            PracticeCue.Contact => "Для прицельного выстрела Стрелку нужно видеть врага. Стены закрывают обзор.",
            PracticeCue.Replace => "Выстави нового робота. Если эликсира мало, дождись пополнения.",
            PracticeCue.Shelter => "На красной краске робот теряет здоровье. На синей урон прекращается.",
            PracticeCue.Reinforce => "Перетащи программу на карточку робота. Следующий выйдет с ней на поле.",
            PracticeCue.Defend => "Синяя база повреждена. Поставь рядом Стрелка лицом к врагу.",
            PracticeCue.Attack => "Красная база повреждена. Направь на неё ещё одного Стрелка.",
            PracticeCue.Endgame => "Если обе базы уцелеют, победит тот, у кого больше закрашенных клеток.",
            _ => ""
        };
    }
}

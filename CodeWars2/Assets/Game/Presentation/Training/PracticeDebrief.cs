using Sprint2.Match;

namespace Sprint2.Training
{
    internal static class PracticeDebrief
    {
        internal static string Tally(RoundResult score) => Tally(score.BlueCells, score.RedCells);

        internal static string Tally(int blue, int red) => $"Синие {blue}    Красные {red}";

        internal static string Title(RoundResult score)
        {
            if (score.BlueBaseDestroyed && score.RedBaseDestroyed) return "Ничья";
            if (score.RedBaseDestroyed) return "Победа";
            if (score.BlueBaseDestroyed) return "Поражение";
            return score.Winner switch
            {
                > 0 => "Победа по территории",
                < 0 => "Поражение по территории",
                _ => "Ничья по территории"
            };
        }

        internal static string Review(PracticeRound round, RoundResult score)
        {
            if (score.BlueBaseDestroyed && score.RedBaseDestroyed) return "Обе базы разрушены одновременно.";
            if (score.RedBaseDestroyed) return "Красная база разрушена.";
            if (score.BlueBaseDestroyed)
                return round.BlueAlive == 0
                    ? "Синяя база разрушена. Оставь немного эликсира на подкрепление."
                    : "Синяя база разрушена. Попробуй поставить у неё Стрелка лицом к проходу.";

            return Tally(score);
        }
    }
}

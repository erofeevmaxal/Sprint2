using Sprint2.Match;

namespace Sprint2.Training
{
    internal static class PracticeDebrief
    {
        internal static string Title(RoundResult score)
        {
            if (score.BlueBaseDestroyed && score.RedBaseDestroyed) return "Ничья · обе базы разрушены";
            if (score.RedBaseDestroyed) return "Победа · красная база разрушена!";
            if (score.BlueBaseDestroyed) return "Поражение · синяя база разрушена";
            return score.Winner switch
            {
                > 0 => "Победа по территории!",
                < 0 => "Поражение по территории",
                _ => "Ничья по территории"
            };
        }

        internal static string Review(PracticeRound round, RoundResult score)
        {
            if (score.BlueBaseDestroyed && score.RedBaseDestroyed)
                return "Обе базы пали в одном бою. В следующей попытке оставь защитника у синей базы.";
            if (score.RedBaseDestroyed)
                return $"Твои роботы на поле к концу боя — {round.BlueAlive} из {round.BlueDeployed}.";
            if (score.BlueBaseDestroyed)
                return round.BlueAlive == 0
                    ? "К концу боя твои роботы выбыли. Попробуй поставить подкрепление ближе к своей базе."
                    : "Твои роботы остались на поле. Попробуй дать одному приказ охранять подход к синей базе.";

            int gained = score.BlueCells - round.BlueStartCells;
            int lostFromPeak = round.BluePeakCells - score.BlueCells;
            if (score.Winner <= 0 && lostFromPeak > 0)
                return $"Синих клеток на пике было {round.BluePeakCells}. Попробуй удержать полосу, которую уже покрасил.";
            if (gained > 0)
                return $"От старта до конца твоя территория выросла на {gained} кл.";
            if (gained < 0)
                return $"За партию ты уступил {-gained} кл. Попробуй двигать заряженную стену в сторону красных клеток.";
            return score.Winner > 0
                ? "Ты сохранил стартовое число клеток до конца отсчёта."
                : "К концу отсчёта у тебя столько же клеток, сколько на старте. Попробуй продвинуть стену дальше.";
        }
    }
}

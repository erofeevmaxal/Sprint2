using Sprint2.Match;

namespace Sprint2.UI
{
    public static class MatchResultText
    {
        public static string Score(MatchState match) => $"Счёт: синие {match.FirstScore} : {match.SecondScore} оранжевые";

        public static string Result(int winner, int slot) => winner == 0 ? "Ничья" :
            winner == slot + 1 ? "Вы победили!" : "Победил соперник";
    }
}

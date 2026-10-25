using Sprint2.Lobby;

namespace Sprint2.Match
{
    public static class MatchRules
    {
        // Winner: 0 = draw, 1 = first player, 2 = second player.
        public static void FinishRound(ref MatchState match, int winner, bool captured = false)
        {
            if (match.Phase != MatchPhase.Simulation) return;

            match.RoundWinner = winner;
            match.FlagCaptured = captured;
            if (winner == 1) match.FirstScore++;
            if (winner == 2) match.SecondScore++;
            match.Phase = MatchPhase.RoundResult;
            match.ReadyMask = 0;
            match.RemainingSeconds = 0;
            match.Deadline = 0;
        }
    }
}

namespace Sprint2.Match
{
    public static class SoloSession
    {
        public static bool Accumulation { get; set; }
        public static bool Sandbox { get; set; } = true;

        public static bool ControlsBothTeams => Sandbox && !Accumulation && !Training.TrainingSession.Active;
    }
}

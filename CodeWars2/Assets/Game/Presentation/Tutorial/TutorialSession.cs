namespace Sprint2.Presentation.Tutorial
{
    public static class TutorialSession
    {
        internal const int Version = 2;
        internal const string PreferencePrefix = "Sprint2.Tutorial.";

        public static bool IsFirstVisit => UnityEngine.PlayerPrefs.GetInt(PreferencePrefix + "Version") != Version;
        public static bool OpenOnLoad { get; set; }
    }
}

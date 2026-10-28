namespace Sprint2.Practice
{
    public static class EditorPracticeMode
    {
        public static bool IsDefault
        {
            get
            {
#if UNITY_EDITOR
                if (!Unity.Multiplayer.PlayMode.CurrentPlayer.IsMainEditor) return false;

                // Unity 6000.3 keeps the selected Play Mode configuration in an internal API.
                var type = System.Type.GetType("Unity.PlayMode.Editor.PlayModeManager, UnityEditor.PlayModeModule");
                var instance = type.BaseType.GetProperty("instance").GetValue(null);
                var configuration = type.GetProperty("ActivePlayModeConfig",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic).GetValue(instance);
                return configuration.GetType().Name == "DefaultPlayModeConfiguration";
#else
                return false;
#endif
            }
        }
    }
}

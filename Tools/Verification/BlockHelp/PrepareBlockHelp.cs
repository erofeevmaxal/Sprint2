using Sprint2.Editor;
using UnityEditor;

public static class PrepareBlockHelp
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.InvalidOperationException("Prepare saved assets in Edit Mode.");
        BlockHelpAssets.Apply();
        return "PASS: saved help panel, tooltip and shell bindings.";
    }
}

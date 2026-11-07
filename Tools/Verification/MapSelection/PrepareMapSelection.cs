using System;
using Sprint2.Editor;
using UnityEditor;

public static class PrepareMapSelection
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Use Edit Mode.");

        AssetDatabase.Refresh();
        ProgrammingBlocksSetup.Rebuild();
        return "Saved the command catalog and map interface prefabs.";
    }
}

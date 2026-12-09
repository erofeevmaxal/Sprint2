using System;
using Sprint2.Editor;
using UnityEditor;

public static class PreparePractice
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Prepare saved tutorial assets in Edit Mode.");
        TutorialAssets.Apply();
        return "PASS: practice button and tutorial bindings saved.";
    }
}

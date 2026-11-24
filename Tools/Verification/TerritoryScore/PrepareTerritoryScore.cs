using System;
using Sprint2.Editor;
using UnityEditor;
using UnityEngine;

public static class PrepareTerritoryScore
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
        const string path = "Assets/Game/Prefabs/ProgrammingShell.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            TerritoryScoreAssets.Apply(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return "Saved TerritoryScore HUD prefab and installed it in ProgrammingShell; existing header clock hidden, HUD overlays the full arena viewport. No game launched.";
    }
}

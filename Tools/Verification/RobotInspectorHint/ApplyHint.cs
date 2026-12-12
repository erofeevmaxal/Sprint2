using System;
using System.Reflection;
using Sprint2.Editor;
using Sprint2.Presentation.Simulation;
using UnityEditor;
using UnityEngine.UI;

public static class ApplyHint
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode required.");

        const string path = "Assets/Game/Prefabs/ProgrammingShell.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            typeof(RobotInspectorAssets).GetMethod("ConfigureHint", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { root });
            var hint = root.GetComponent<MatchControlsView>().InspectorHint;
            var frame = hint.transform.parent.GetComponent<Image>();
            if (frame == null || frame.raycastTarget || hint.raycastTarget || hint.fontSize != 11)
                throw new Exception("Hint frame must be readable and pass pointer input through.");
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        return "Saved compact framed inspector hint in ProgrammingShell. Edit Mode only.";
    }
}

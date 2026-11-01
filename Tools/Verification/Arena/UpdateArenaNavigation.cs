using Sprint2.Presentation.Simulation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class UpdateArenaNavigation
{
    public static string Run()
    {
        Sprint2.Editor.ArenaPreviewSetup.UpdateViewport();

        var shell = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        var navigation = shell.GetComponentInChildren<ArenaViewportNavigation>(true);
        if (navigation == null || !navigation.GetComponent<RawImage>().raycastTarget)
            throw new System.Exception("Arena navigation must be saved on the interactive viewport image.");

        return "Saved arena viewport navigation with middle-button dragging and cursor-anchored zoom. Play Mode was not entered.";
    }
}

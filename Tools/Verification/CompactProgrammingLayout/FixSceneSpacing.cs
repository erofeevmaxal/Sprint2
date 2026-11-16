using System;
using System.IO;
using Sprint2.Programming;
using UnityEngine;

public static class FixSceneSpacing
{
    public static string Run()
    {
        var scene = File.ReadAllText(Path.Combine(Application.dataPath, "Game/Scenes/Main.unity"));
        if (scene.Contains("target: {fileID: 6260848349262935773"))
            throw new Exception("Content layout still has scene overrides.");

        var menu = UnityEngine.Object.FindFirstObjectByType<ProgrammingMenu>();
        var content = (RectTransform)menu.transform.Find("Content");
        var header = (RectTransform)menu.transform.Find("Header");
        content.offsetMin = Vector2.zero;
        content.offsetMax = new Vector2(0, -header.rect.height);
        Canvas.ForceUpdateCanvases();

        var headerCorners = new Vector3[4];
        var toolbarCorners = new Vector3[4];
        header.GetWorldCorners(headerCorners);
        ((RectTransform)menu.Editor.transform.Find("CodeToolbar")).GetWorldCorners(toolbarCorners);
        if (Mathf.Abs(toolbarCorners[1].y - headerCorners[0].y) > 0.01f)
            throw new Exception("Toolbar does not align with header bottom.");

        return "PASS: obsolete scene override removed; current toolbar top matches header bottom without overlap.";
    }
}

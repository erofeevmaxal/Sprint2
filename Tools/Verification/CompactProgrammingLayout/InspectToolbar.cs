using System.Text;
using Sprint2.Programming;
using UnityEngine;

public static class InspectToolbar
{
    public static string Run()
    {
        var menu = Object.FindFirstObjectByType<ProgrammingMenu>();
        var result = new StringBuilder();
        foreach (var path in new[] { "Header", "Content", "Content/ProgrammingEditor", "Content/ProgrammingEditor/CodeToolbar" })
            Describe((RectTransform)menu.transform.Find(path), result);
        foreach (var rect in menu.Editor.transform.Find("CodeToolbar").GetComponentsInChildren<RectTransform>())
            Describe(rect, result);
        return result.ToString();
    }

    private static void Describe(RectTransform rect, StringBuilder result)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        result.AppendLine($"{rect.name}: y={corners[0].y}..{corners[1].y}, anchors={rect.anchorMin}/{rect.anchorMax}, offsets={rect.offsetMin}/{rect.offsetMax}, scale={rect.lossyScale}");
    }
}

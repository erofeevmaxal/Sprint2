using Sprint2.Editor;
using Sprint2.Programming;
using UnityEditor;
using UnityEngine;

public static class ApplyHeaderLayout
{
    public static string Run()
    {
        Save("Assets/Game/Prefabs/ProgrammingEditor.prefab", false);
        Save("Assets/Game/Prefabs/ProgrammingShell.prefab", true);
        var live = Object.FindFirstObjectByType<ProgrammingMenu>();
        if (live != null)
        {
            ProgrammingHeaderLayout.ApplyShell(live.gameObject);
            ProgrammingHeaderLayout.ApplyEditor(live.Editor.gameObject);
            var panel = live.Editor.GetComponent<ProgrammingToolboxPanel>();
            if (!panel.IsOpen)
            {
                ((RectTransform)panel.Toggle.transform).anchoredPosition = new Vector2(-18, -24);
                panel.Caption.text = "‹";
            }
            Canvas.ForceUpdateCanvases();
        }
        return "Saved compact header, editor toolbar and palette arrow; updated current interface.";
    }

    private static void Save(string path, bool shell)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (shell) ProgrammingHeaderLayout.ApplyShell(root);
            else ProgrammingHeaderLayout.ApplyEditor(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

using Sprint2.Programming;
using UnityEditor;
using UnityEngine;

public static class UpdateLayout
{
    public static string Run()
    {
        UpdateEditor();
        UpdateShell();
        return "Updated right-docked toolbox and merged match controls into header.";
    }

    private static void UpdateEditor()
    {
        const string path = "Assets/Game/Prefabs/ProgrammingEditor.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var panel = root.GetComponent<ProgrammingToolboxPanel>();
            var toolbox = (RectTransform)panel.Toolbox.transform;
            toolbox.anchorMin = new Vector2(1, 0);
            toolbox.anchorMax = Vector2.one;
            toolbox.pivot = new Vector2(1, 0.5f);
            toolbox.anchoredPosition = Vector2.zero;

            var flyout = (RectTransform)toolbox.Find("BlockScrollList");
            flyout.anchorMin = Vector2.zero;
            flyout.anchorMax = new Vector2(0, 1);
            flyout.pivot = new Vector2(1, 0.5f);
            flyout.anchoredPosition = Vector2.zero;

            var scroll = (RectTransform)panel.Scroll.transform;
            scroll.offsetMin = Vector2.zero;
            scroll.offsetMax = new Vector2(-toolbox.rect.width, 0);
            panel.Caption.text = "Блоки ›";
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateShell()
    {
        const string path = "Assets/Game/Prefabs/ProgrammingShell.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var header = root.transform.Find("Header");
            var title = header.Find("Title");
            if (title != null) Object.DestroyImmediate(title.gameObject);

            var controls = root.transform.Find("MatchControls") as RectTransform;
            if (controls != null) controls.SetParent(header, false);
            else controls = (RectTransform)header.Find("MatchControls");
            controls.anchorMin = Vector2.zero;
            controls.anchorMax = Vector2.one;
            controls.pivot = new Vector2(0.5f, 0.5f);
            controls.offsetMin = Vector2.zero;
            controls.offsetMax = new Vector2(-448, 0);

            ((RectTransform)root.transform.Find("Content")).offsetMin = Vector2.zero;
            ((RectTransform)root.transform.Find("ProgramWarning")).anchoredPosition = new Vector2(12, 12);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

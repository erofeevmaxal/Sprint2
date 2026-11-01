using Sprint2.Programming;
using UnityEditor;
using UnityEngine;

public static class UpdateProgramTabs
{
    public static string Run()
    {
        const string path = "Assets/Game/Prefabs/ProgrammingEditor.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);

        try
        {
            var editor = root.GetComponent<NativeProgrammingEditor>();

            for (int i = 0; i < editor.UnitButtons.Length; i++)
            {
                var rect = (RectTransform)editor.UnitButtons[i].transform;
                rect.anchorMin = new Vector2(i / (float)editor.UnitButtons.Length, 1);
                rect.anchorMax = new Vector2((i + 1) / (float)editor.UnitButtons.Length, 1);
                rect.pivot = new Vector2(0.5f, 1);
                rect.offsetMin = new Vector2(4, -36);
                rect.offsetMax = new Vector2(-4, 0);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            return "Saved robot tabs with proportional widths and 4-pixel side insets.";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

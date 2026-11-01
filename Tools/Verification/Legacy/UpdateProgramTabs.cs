const string path = "Assets/Game/Prefabs/ProgrammingEditor.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
try
{
    var editor = root.GetComponent<Sprint2.Programming.NativeProgrammingEditor>();
    for (int i = 0; i < editor.UnitButtons.Length; i++)
    {
        var rect = (UnityEngine.RectTransform)editor.UnitButtons[i].transform;
        rect.anchorMin = rect.anchorMax = new UnityEngine.Vector2(0, 1);
        rect.pivot = new UnityEngine.Vector2(0, 1);
        rect.sizeDelta = new UnityEngine.Vector2(160, 36);
        rect.anchoredPosition = new UnityEngine.Vector2(i * 164 + 4, 0);
    }

    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
}
finally
{
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
return "Saved program tabs: width 160, spacing 4, anchored left.";

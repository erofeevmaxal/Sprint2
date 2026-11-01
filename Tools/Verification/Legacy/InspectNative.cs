var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/Prefabs/ProgrammingEditor.prefab");
var view = prefab.GetComponentInChildren<UBlockly.UGUI.WorkspaceView>(true);
var lines = new System.Collections.Generic.List<string>();
foreach (var t in view.GetComponentsInChildren<UnityEngine.RectTransform>(true)) {
 if (t.parent == view.transform || t.GetComponent<UBlockly.UGUI.BaseToolbox>() != null || t.GetComponent<UnityEngine.UI.ScrollRect>() != null)
 lines.Add(t.name + " active=" + t.gameObject.activeSelf + " size=" + t.sizeDelta + " anchors=" + t.anchorMin + " / " + t.anchorMax + " offsets=" + t.offsetMin + " / " + t.offsetMax);
}
return string.Join("\n", lines) + "\nToolbox=" + view.Toolbox + " Coding=" + view.CodingArea;

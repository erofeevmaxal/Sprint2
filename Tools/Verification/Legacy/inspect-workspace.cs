var root = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/Prefabs/ProgrammingEditor.prefab");
var items = new System.Collections.Generic.List<object>();
foreach (var rect in root.GetComponentsInChildren<UnityEngine.RectTransform>(true))
{
    var image = rect.GetComponent<UnityEngine.UI.Image>();
    var text = rect.GetComponent<UnityEngine.UI.Text>();
    if (rect.name == "MenuItem" || rect.name == "ColorTip" || rect.name == "ColorBg" || rect.name == "ClassicToolbox" || rect.name == "BlockScrollList" || rect.name == "Title" || rect.name == "Workspace" || rect.name == "CodingPanel")
        items.Add(new { path = UnityEditor.AnimationUtility.CalculateTransformPath(rect, root.transform), active = rect.gameObject.activeSelf, size = rect.sizeDelta.ToString(), color = image != null ? image.color.ToString() : "", text = text != null ? text.text : "", fontSize = text != null ? text.fontSize : 0 });
}
var views = UBlockly.UGUI.BlockViewSettings.Get();
var prefabs = new System.Collections.Generic.List<object>();
foreach (var prefab in new[] { views.PrefabFieldLabel, views.PrefabFieldInput, views.PrefabFieldVariable })
{
    foreach (var text in prefab.GetComponentsInChildren<UnityEngine.UI.Text>(true))
        prefabs.Add(new { prefab = prefab.name, name = text.name, font = text.fontSize, color = text.color.ToString() });
}
return Newtonsoft.Json.JsonConvert.SerializeObject(new { items, prefabs });

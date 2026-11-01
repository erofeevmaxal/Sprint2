var editor = UnityEngine.Object.FindFirstObjectByType<Sprint2.Programming.NativeProgrammingEditor>();
var result = new System.Collections.Generic.List<object>();
foreach (var block in editor.Workspace.Workspace.BlockDB.Values)
{
    var view = editor.Workspace.GetBlockView(block);
    if (view == null || view.InToolbox) continue;
    result.Add(new { type = block.Type, xy = view.XY.ToString(), scale = view.transform.localScale.ToString(), parent = view.transform.parent.name, world = view.transform.position.ToString(), size = view.Size.ToString() });
}
return Newtonsoft.Json.JsonConvert.SerializeObject(result);

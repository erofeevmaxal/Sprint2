var editor = UnityEngine.Object.FindFirstObjectByType<Sprint2.Programming.NativeProgrammingEditor>();
var pan = editor.Workspace.CodingArea.GetComponentInParent<Sprint2.Programming.ProgrammingCanvasPan>();
var scroll = pan.GetComponent<UnityEngine.UI.ScrollRect>();
void Check(bool valid, string message)
{
    if (!valid) throw new System.InvalidOperationException(message);
}
string Snapshot() => UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(editor.Workspace.Workspace));

UnityEngine.Canvas.ForceUpdateCanvases();
var content = scroll.content;
var position = content.anchoredPosition;
var center = UnityEngine.RectTransformUtility.WorldToScreenPoint(null, scroll.viewport.TransformPoint(scroll.viewport.rect.center));
string original = Snapshot();
Check(pan.BeginPan(center), "Middle pan starts over canvas");
pan.DragPan(center + new UnityEngine.Vector2(60, 40));
Check(content.anchoredPosition != position, "Canvas moves");
pan.EndPan();
var after = content.anchoredPosition;
pan.DragPan(center + new UnityEngine.Vector2(120, 80));
Check(content.anchoredPosition == after, "Release ends panning");
content.anchoredPosition = position;

var block = editor.Workspace.GetBlockView(editor.Workspace.Workspace.GetTopBlocks(false)[0]);
var blockPosition = block.XY;
var middle = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
{
    button = UnityEngine.EventSystems.PointerEventData.InputButton.Middle,
    position = center
};
block.OnBeginDrag(middle);
middle.position += new UnityEngine.Vector2(80, 20);
block.OnDrag(middle);
block.OnEndDrag(middle);
Check(block.XY == blockPosition, "Middle drag does not move block");
Check(Snapshot() == original, "Middle drag preserves connections and code");
Check(!scroll.horizontal && !scroll.vertical, "Left dragging canvas disabled");
Check(!pan.BeginPan(new UnityEngine.Vector2(UnityEngine.Screen.width - 20, UnityEngine.Screen.height / 2)), "Simulation does not pan");
return new { passed = true, checks = 7 };

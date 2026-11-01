var menu = UnityEngine.Object.FindFirstObjectByType<Sprint2.Programming.ProgrammingMenu>();
var editor = menu.Editor;
var toolbox = editor.GetComponent<Sprint2.Programming.ProgrammingToolboxPanel>();
var files = editor.GetComponent<Sprint2.Programming.ProgrammingToolsTab>();
var zoom = editor.Workspace.CodingArea.GetComponentInParent<Sprint2.Programming.ProgrammingWorkspaceZoom>();
var simulation = menu.GetComponent<Sprint2.Programming.MatchViewLayout>().SimulationPanel;
string Snapshot() => UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(editor.Workspace.Workspace));
void Check(bool valid, string message)
{
    if (!valid) throw new System.InvalidOperationException(message);
}

string original = Snapshot();
Check(simulation.childCount == 0, "Simulation must be empty");
Check(UnityEngine.Camera.main.enabled, "Camera must remain enabled");
menu.Splitter.Position = 0.66f;
menu.Splitter.Apply();
menu.CodeButton.onClick.Invoke();
Check(menu.Splitter.Position == 1 && editor.gameObject.activeSelf, "Code mode");
Check(!simulation.gameObject.activeSelf && !menu.Splitter.gameObject.activeSelf, "Code fills workspace");
menu.SimulationButton.onClick.Invoke();
Check(menu.Splitter.Position == 0 && !editor.gameObject.activeSelf, "Simulation mode");
Check(simulation.gameObject.activeSelf && simulation.anchorMin.x == 0, "Simulation fills workspace");
menu.SplitButton.onClick.Invoke();
Check(UnityEngine.Mathf.Approximately(menu.Splitter.Position, 0.66f), "Split ratio preserved");
Check(editor.gameObject.activeSelf && menu.Splitter.gameObject.activeSelf, "Split controls");

toolbox.Toggle.onClick.Invoke();
Check(!toolbox.Toolbox.gameObject.activeSelf, "Toolbox collapsed");
Check(toolbox.Scroll.GetComponent<UnityEngine.RectTransform>().offsetMin.x == 0, "Canvas expands left");
menu.ShowSimulation();
menu.ShowCode();
Check(!toolbox.Toolbox.gameObject.activeSelf, "Collapsed state preserved");
toolbox.Toggle.onClick.Invoke();
Check(toolbox.Toolbox.gameObject.activeSelf, "Toolbox restored");
Check(toolbox.Scroll.GetComponent<UnityEngine.RectTransform>().offsetMin.x > 0, "Toolbox space restored");

var area = (UnityEngine.RectTransform)editor.transform.Find("WorkspaceArea");
var offset = area.offsetMax;
files.Toggle.onClick.Invoke();
Check(files.Panel.activeSelf && area.offsetMax == offset, "File menu does not move canvas");
files.Dismiss.onClick.Invoke();
Check(!files.Panel.activeSelf, "File menu closes");
zoom.FrameButton.onClick.Invoke();
float scale = editor.Workspace.CodingArea.localScale.x;
menu.ShowSimulation();
menu.ShowSplit();
Check(UnityEngine.Mathf.Approximately(editor.Workspace.CodingArea.localScale.x, scale), "Zoom preserved");
Check(Snapshot() == original, "Program content preserved");
menu.Splitter.Position = 0.6f;
menu.Splitter.Apply();
UnityEngine.Canvas.ForceUpdateCanvases();
zoom.FrameAll();
return new { passed = true, flows = 12, simulationChildren = simulation.childCount, scale = editor.Workspace.CodingArea.localScale.x };

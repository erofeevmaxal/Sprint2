if (!UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Play Mode required.");

var editor = UnityEngine.Object.FindFirstObjectByType<Sprint2.Programming.NativeProgrammingEditor>();
if (editor == null || editor.Workspace.Workspace == null) throw new System.Exception("Editor did not initialize.");

int missing = 0;
foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
    foreach (var item in root.GetComponentsInChildren<UnityEngine.Transform>(true))
        missing += UnityEditor.GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject);
if (missing != 0) throw new System.Exception("Missing scene scripts: " + missing);

foreach (var world in Unity.Entities.World.All)
    if ((world.Flags & Unity.Entities.WorldFlags.GameServer) == Unity.Entities.WorldFlags.GameServer ||
        (world.Flags & Unity.Entities.WorldFlags.GameClient) == Unity.Entities.WorldFlags.GameClient)
        throw new System.Exception("Unexpected network world: " + world.Name);

var definitions = UBlockly.BlockFactory.Instance.GetAllBlockDefinitions();
if (definitions.Count != 30) throw new System.Exception("Block catalogue changed: " + definitions.Count);

var workspace = new UBlockly.Workspace();
var copy = new UBlockly.Workspace();
try
{
    var blocks = new System.Collections.Generic.Dictionary<string, UBlockly.Block>();
    foreach (string type in definitions.Keys)
    {
        if (UBlockly.BlockResMgr.Get().LoadBlockViewPrefab(type) == null)
            throw new System.Exception("Missing block prefab: " + type);
        blocks[type] = workspace.NewBlock(type);
    }

    blocks["unit_start"].NextConnection.Connect(blocks["unit_repeat"].PreviousConnection);
    blocks["unit_repeat"].SetFieldValue("COUNT", "7");
    blocks["unit_repeat"].GetInput("BODY").Connection.Connect(blocks["unit_wait"].PreviousConnection);

    string xml = UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(workspace));
    UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(xml), copy);
    if (workspace.GetAllBlocks().Count != copy.GetAllBlocks().Count)
        throw new System.Exception("Document round trip lost blocks.");

    var restored = copy.GetBlockById(blocks["unit_repeat"].ID);
    if (restored.GetFieldValue("COUNT") != "7" || restored.GetInput("BODY").ConnectedBlock == null)
        throw new System.Exception("Document round trip lost fields or connections.");
}
finally
{
    workspace.Dispose();
    copy.Dispose();
}

var splitter = UnityEngine.Object.FindFirstObjectByType<Sprint2.Programming.ProgrammingSplitter>();
var layout = UnityEngine.Object.FindFirstObjectByType<Sprint2.Programming.MatchViewLayout>();
float originalPosition = splitter.Position;
try
{
    foreach (float position in new[] { 0f, 0.3f, 0.5f, 1f })
    {
        splitter.Position = position;
        splitter.Apply();
        layout.Apply(position);
        if (!UnityEngine.Mathf.Approximately(splitter.EditorPanel.anchorMax.x, position))
            throw new System.Exception("Splitter panel mismatch.");
    }
}
finally
{
    splitter.Position = originalPosition;
    splitter.Apply();
    layout.Apply(originalPosition);
}

string originalDocument = UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(editor.Workspace.Workspace));
string originalName = editor.SaveName.text;
string originalFeedback = editor.Feedback.text;
string scratchName = "Codex-UI-Check-" + System.Guid.NewGuid().ToString("N");
string scratchPath = System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "Programs", scratchName + ".json");
try
{
    editor.SaveName.text = scratchName;
    editor.SaveButton.onClick.Invoke();
    if (!System.IO.File.Exists(scratchPath)) throw new System.Exception("Save button did not save a document.");

    int savedIndex = editor.Files.options.FindIndex(option => option.text == scratchName);
    if (savedIndex < 0) throw new System.Exception("Saved document not listed.");
    editor.Files.value = savedIndex;
    editor.LoadButton.onClick.Invoke();

    string loaded = UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(editor.Workspace.Workspace));
    if (loaded != originalDocument) throw new System.Exception("Save/load changed the document.");
}
finally
{
    if (System.IO.File.Exists(scratchPath)) System.IO.File.Delete(scratchPath);
    editor.SaveName.text = originalName;
    typeof(Sprint2.Programming.NativeProgrammingEditor).GetMethod("RefreshFiles", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(editor, null);
    editor.Feedback.text = originalFeedback;
}

return "PASS: standalone editor, no network worlds or missing scripts, 30 block prefabs, nested connections/fields/XML, split viewport, actual Save/Load buttons.";

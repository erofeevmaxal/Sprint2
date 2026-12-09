using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Sprint2.Match;
using Sprint2.Programming;
using Sprint2.Programming.Compilation;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class TutorialExampleAppendChecks
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Examples = "Assets/Game/Programming/Examples/";

    public static string Run()
    {
        Require(EditorApplication.isPlaying && Application.isPlaying, "Play Mode only. Start from StartMenu or an empty scene.");
        Require(UnityEngine.Object.FindObjectsByType<NativeProgrammingEditor>(FindObjectsInactive.Include,
            FindObjectsSortMode.None).Length == 0 && BlocklyUI.WorkspaceView == null,
            "An existing programming workspace is open. Run this isolated fixture in StartMenu Play Mode, not in a live match.");
        string savePath = Path.Combine(Application.persistentDataPath, "Programs", "Автосохранение-0.json");
        byte[] previousSave = File.Exists(savePath) ? File.ReadAllBytes(savePath) : null;
        bool previousMode = SoloSession.Accumulation;
        var errors = new List<string>();
        void RecordError(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add(message);
        }
        Application.logMessageReceived += RecordError;
        try
        {
            SoloSession.Accumulation = false;
            using (var fixture = new PlayModeFixture()) CheckAppend(fixture.Editor);
            using (var fixture = new PlayModeFixture()) CheckEmptyAndGuards(fixture.Editor);
            Require(errors.Count == 0, "Unity logged errors during the fixture: " + string.Join(" | ", errors));
            return "PASS (Play Mode): append closes an open toolbox category and preserves pending edits, existing tabs/names and history; unique names, selection and autosave; zero tabs; invalid XML, malformed disconnected blocks and editing/accumulation guards; no Unity errors. Isolated editor fixture, no live match changed.";
        }
        finally
        {
            Application.logMessageReceived -= RecordError;
            SoloSession.Accumulation = previousMode;
            if (previousSave != null) File.WriteAllBytes(savePath, previousSave);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }
    }

    private static void CheckAppend(NativeProgrammingEditor editor)
    {
        var originalButtons = editor.UnitButtons.ToArray();
        string untouched = Programs(editor)[1];
        editor.Workspace.Workspace.GetBlockById("shooter_start").SetFieldValue("NAME", "my_start");
        string pending = Xml.DomToText(Xml.WorkspaceToDom(editor.Workspace.Workspace));
        Require(pending != Programs(editor)[0], "Fixture has no pending edit.");

        var toolbox = (ClassicToolbox)editor.Workspace.Toolbox;
        toolbox.ShowBlockCategory("unit");
        var categories = (Dictionary<string, Toggle>)typeof(BaseToolbox).GetField("mMenuList", Hidden).GetValue(toolbox);
        categories["unit"].isOn = true;
        var flyout = (GameObject)typeof(ClassicToolbox).GetField("m_BlockScrollList", Hidden).GetValue(toolbox);
        Require(flyout.activeInHierarchy && categories["unit"].isOn,
            "Regression fixture must have an open, selected movement category before appending.");

        string source = AssetDatabase.LoadAssetAtPath<TextAsset>(Examples + "Shooter.xml").text;
        Require(Append(editor, "Стрелок", source, out int slot, out var error), error);
        Require(!flyout.activeSelf && !categories["unit"].isOn && toolbox.gameObject.activeInHierarchy,
            "Appending left the category covering the new program, or hid the entire toolbox menu.");
        Require(slot == 2 && editor.UnitButtons.Length == 3 && Selected(editor) == slot,
            "Example was not selected in a fresh tab.");
        Require(Programs(editor)[0] == pending && Programs(editor)[1] == untouched,
            "Appending lost the current draft or changed another program.");
        Require(Names(editor).SequenceEqual(new[] { "Стрелок", "Мой маршрут", "Стрелок (2)" }),
            "Existing names changed or the new name is not unique.");
        Require(ReferenceEquals(originalButtons[0], editor.UnitButtons[0])
            && ReferenceEquals(originalButtons[1], editor.UnitButtons[1]), "Existing tabs were replaced.");

        Require(Append(editor, "Стрелок", source, out slot, out error) && slot == 3, error);
        Require(Names(editor)[slot] == "Стрелок (3)", "A second copy reused an existing name.");
        Call(editor, "Select", 2);
        Require(editor.Workspace.Workspace.GetBlockById("shooter_start").GetFieldValue("NAME") == "start",
            "Repeated source IDs mixed separate documents.");
        Call(editor, "Select", 0);
        Require(editor.Workspace.Workspace.GetBlockById("shooter_start").GetFieldValue("NAME") == "my_start",
            "Switching back lost the preserved draft.");
        var history = Get(editor, "history");
        string previous = (string)history.GetType().GetMethod("Undo", Hidden).Invoke(history, new object[] { 0, pending });
        Require(previous != null && previous != pending, "Appending cleared the existing undo history.");

        var saved = Newtonsoft.Json.Linq.JObject.Parse(ProgramStorage.Load("Автосохранение-0"));
        Require((int)saved["version"] == 3 && saved["programs"].Count() == 4
            && (string)saved["programs"][0] == pending && (string)saved["programs"][1] == untouched,
            "Autosave did not retain the complete set.");
    }

    private static void CheckEmptyAndGuards(NativeProgrammingEditor editor)
    {
        CheckMalformedDisconnectedBlocks(editor);
        string xml = AssetDatabase.LoadAssetAtPath<TextAsset>(Examples + "ShortRoute.xml").text;
        string before = JsonUtility.ToJson(Get(editor, "data"));
        Set(editor, "initialized", false);
        Reject(editor, xml, before);
        Set(editor, "initialized", true);
        Set(editor, "editingAllowed", false);
        Reject(editor, xml, before);
        Set(editor, "editingAllowed", true);
        Set(editor, "accumulation", true);
        Reject(editor, xml, before);
        Set(editor, "accumulation", false);
        SoloSession.Accumulation = true;
        Reject(editor, xml, before);
        SoloSession.Accumulation = false;
        Reject(editor, "<xml/>", before);
        Reject(editor, "<xml>", before);

        editor.Workspace.CleanViews();
        foreach (var button in editor.UnitButtons) UnityEngine.Object.DestroyImmediate(button.gameObject);
        editor.UnitButtons = Array.Empty<Button>();
        SetData(editor, Array.Empty<string>(), Array.Empty<string>());
        Set(editor, "selected", -1);
        Call(editor, "Show");
        Call(editor, "ApplyEditing");
        Require(!editor.BlockInput.interactable, "Empty editor unexpectedly allows block editing.");
        Require(Append(editor, "Короткий обход", xml, out int slot, out var error), error);
        Require(slot == 0 && Selected(editor) == 0 && Programs(editor).Length == 1
            && editor.UnitButtons.Length == 1 && editor.BlockInput.interactable,
            "An example could not be added after deleting every program.");
    }

    private static void CheckMalformedDisconnectedBlocks(NativeProgrammingEditor editor)
    {
        var document = System.Xml.Linq.XElement.Parse(
            AssetDatabase.LoadAssetAtPath<TextAsset>(Examples + "Shooter.xml").text);
        document.Add(System.Xml.Linq.XElement.Parse(
            "<block type=\"unit_int\" id=\"orphan_value\"><field name=\"VALUE\">1</field>"
            + "<next><block type=\"unit_int\" id=\"orphan_next\"><field name=\"VALUE\">2</field></block></next></block>"));
        string malformed = document.ToString();
        Require(BlockProgramCompiler.TryCompile(malformed, out _, out _),
            "Regression must reach model import: executable states should still compile.");

        var workspace = editor.Workspace.Workspace;
        workspace.GetBlockById("shooter_start").SetFieldValue("NAME", "pending_before_rejected_import");
        string workspaceBefore = Xml.DomToText(Xml.WorkspaceToDom(workspace));
        string dataBefore = JsonUtility.ToJson(Get(editor, "data"));
        string historyBefore = Newtonsoft.Json.JsonConvert.SerializeObject(Get(Get(editor, "history"), "snapshots"));
        var buttonsBefore = editor.UnitButtons.ToArray();
        var viewBefore = BlocklyUI.WorkspaceView;
        var canvasBefore = BlocklyUI.UICanvas;
        object snapshotBefore = Get(editor, "lastSnapshot");
        int selectedBefore = Selected(editor);
        var workspaceRegistry = (System.Collections.IDictionary)typeof(Workspace)
            .GetField("mWorkspaceDB", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        int workspaceCountBefore = workspaceRegistry.Count;
        string savePath = Path.Combine(Application.persistentDataPath, "Programs", "Автосохранение-0.json");
        byte[] saveBefore = File.Exists(savePath) ? File.ReadAllBytes(savePath) : null;

        Require(!Append(editor, "Повреждённый пример", malformed, out int slot, out string error)
            && slot == -1 && error?.Contains("структуру и соединения блоков") == true, "Malformed model import needs a friendly rejection.");
        Require(ReferenceEquals(workspace, editor.Workspace.Workspace) && ReferenceEquals(viewBefore, BlocklyUI.WorkspaceView)
            && ReferenceEquals(canvasBefore, BlocklyUI.UICanvas) && workspaceRegistry.Count == workspaceCountBefore,
            "Preflight replaced the active Blockly workspace or leaked its temporary model.");
        Require(Xml.DomToText(Xml.WorkspaceToDom(workspace)) == workspaceBefore && Selected(editor) == selectedBefore
            && buttonsBefore.SequenceEqual(editor.UnitButtons) && JsonUtility.ToJson(Get(editor, "data")) == dataBefore,
            "Rejected model import changed tabs, selection, saved data or pending workspace edits.");
        Require(Equals(Get(editor, "lastSnapshot"), snapshotBefore)
            && Newtonsoft.Json.JsonConvert.SerializeObject(Get(Get(editor, "history"), "snapshots")) == historyBefore,
            "Rejected model import changed undo history.");
        Require(saveBefore == null ? !File.Exists(savePath)
            : File.Exists(savePath) && saveBefore.SequenceEqual(File.ReadAllBytes(savePath)),
            "Rejected model import changed autosave bytes.");
    }

    private static void Reject(NativeProgrammingEditor editor, string xml, string before)
    {
        int tabs = editor.UnitButtons.Length;
        int selected = Selected(editor);
        Require(!Append(editor, "Недоступный пример", xml, out int slot, out var error)
            && slot == -1 && !string.IsNullOrWhiteSpace(error), "Expected a clear rejection.");
        Require(JsonUtility.ToJson(Get(editor, "data")) == before && editor.UnitButtons.Length == tabs
            && Selected(editor) == selected, "Rejected import changed the editor.");
    }

    private static bool Append(NativeProgrammingEditor editor, string title, string xml, out int slot, out string error)
    {
        var args = new object[] { title, xml, -1, null };
        bool result = (bool)Call(editor, "TryAppendExample", args);
        slot = (int)args[2];
        error = (string)args[3];
        return result;
    }

    private static string[] Programs(NativeProgrammingEditor editor) =>
        (string[])Get(editor, "data").GetType().GetField("programs").GetValue(Get(editor, "data"));

    private static string[] Names(NativeProgrammingEditor editor) =>
        (string[])Get(editor, "data").GetType().GetField("names").GetValue(Get(editor, "data"));

    private static int Selected(NativeProgrammingEditor editor) => (int)Get(editor, "selected");

    private static object Get(object target, string name) => target.GetType().GetField(name, Hidden).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Hidden).SetValue(target, value);

    private static object Call(object target, string name, params object[] args)
    {
        try { return target.GetType().GetMethod(name, Hidden).Invoke(target, args); }
        catch (TargetInvocationException error) { throw new InvalidOperationException(name + " failed", error.InnerException); }
    }

    private static void SetData(NativeProgrammingEditor editor, string[] programs, string[] names)
    {
        var field = typeof(NativeProgrammingEditor).GetField("data", Hidden);
        string json = Newtonsoft.Json.JsonConvert.SerializeObject(new { version = 3, programs, names });
        field.SetValue(editor, JsonUtility.FromJson(json, field.FieldType));
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class PlayModeFixture : IDisposable
    {
        private readonly GameObject host;
        private readonly WorkspaceView previousView;
        private readonly Canvas previousCanvas;
        internal readonly NativeProgrammingEditor Editor;

        internal PlayModeFixture()
        {
            previousView = BlocklyUI.WorkspaceView;
            previousCanvas = BlocklyUI.UICanvas;
            host = new GameObject("Tutorial append fixture", typeof(RectTransform));
            host.hideFlags = HideFlags.HideAndDontSave;
            host.SetActive(false);
            try
            {
                var canvas = host.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.enabled = false;
                ((RectTransform)host.transform).sizeDelta = new Vector2(1280, 800);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingEditor.prefab");
                var root = UnityEngine.Object.Instantiate(prefab, host.transform, false);
                Editor = root.GetComponent<NativeProgrammingEditor>();

                // Use a real runtime instance: UBlockly disposes views with Destroy.
                // No shell, match controllers or automatic NativeProgrammingEditor.Initialize are present.
                host.SetActive(true);
                Require(Editor.Workspace.Workspace != null && BlocklyUI.WorkspaceView == Editor.Workspace,
                    "Runtime workspace did not initialize.");
                Set(Editor, "canvas", canvas);
                typeof(NativeProgrammingEditor).GetProperty("ProgramTabs", Hidden).SetValue(Editor,
                    (RectTransform)Editor.UnitButtons[0].transform.parent);

                string shooter = AssetDatabase.LoadAssetAtPath<TextAsset>(Examples + "Shooter.xml").text;
                string route = AssetDatabase.LoadAssetAtPath<TextAsset>(Examples + "ShortRoute.xml").text;
                Require(Editor.UnitButtons.Length == 2, "Expected the saved editor's two initial tabs.");
                SetData(Editor, new[] { shooter, route }, new[] { "Стрелок", "Мой маршрут" });
                Set(Editor, "selected", 0);
                Set(Editor, "initialized", true);
                Set(Editor, "editingAllowed", true);
                Set(Editor, "accumulation", false);
                Call(Editor, "Show");
                Call(Editor, "ApplyEditing");
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            try
            {
                if (Editor != null)
                {
                    Set(Editor, "initialized", false);
                    if (Editor.Workspace.Workspace != null) Editor.Workspace.UnBindModel();
                }
            }
            finally
            {
                // Restore globals before OnDestroy so the fixture cannot dispose shared Blockly resources.
                BlocklyUI.WorkspaceView = previousView;
                BlocklyUI.UICanvas = previousCanvas;
                // Only fixture-owned objects are destroyed immediately, before reporting success.
                if (host != null) UnityEngine.Object.DestroyImmediate(host);
            }
        }
    }
}

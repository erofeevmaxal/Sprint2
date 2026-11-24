using System;
using System.Linq;
using System.Xml.Linq;
using Sprint2.Programming;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;

public static class UnityBlockChecks
{
    public static string CheckRemovedRequests()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Only Edit Mode is allowed.");

        Blockly.Dispose();
        Blockly.Init();
        var definitions = BlockFactory.Instance.GetAllBlockDefinitions();
        var toolbox = ToolboxConfig.Load().BlockCategoryList.SelectMany(category => category.BlockList).ToArray();
        foreach (string type in new[] { "unit_request_point", "unit_request_object", "unit_request_ready" })
            if (definitions.ContainsKey(type) || toolbox.Contains(type) || BlockResMgr.Get().LoadBlockViewPrefab(type) != null)
                throw new InvalidOperationException("Retired request block remains registered: " + type);

        var saveType = typeof(NativeProgrammingEditor).Assembly.GetType("Sprint2.Programming.BlockProgramSave", true);
        const string oldProgram = "<xml><block type='unit_state'><next><block type='unit_if'>"
            + "<value name='CONDITION'><shadow type='unit_bool'/><block type='unit_request_ready'/></value>"
            + "<statement name='BODY'><block type='unit_move_to_object'>"
            + "<value name='ENTITY'><block type='unit_request_point'/></value>"
            + "<next><block type='unit_wait'/></next></block></statement>"
            + "</block></next></block><block type='unit_request_object'/></xml>";
        string json = Newtonsoft.Json.JsonConvert.SerializeObject(new { version = 3, programs = new[] { oldProgram } });
        var save = saveType.GetMethod("Read").Invoke(null, new object[] { json });
        var xml = XElement.Parse(((string[])saveType.GetField("programs").GetValue(save))[0]);
        var types = xml.Descendants().Select(element => (string)element.Attribute("type")).Where(type => type != null);
        if (!types.SequenceEqual(new[] { "unit_state", "unit_if", "unit_bool", "unit_move_to_object", "unit_wait" })
            || xml.Descendants("value").Count() != 1)
            throw new InvalidOperationException("Retired block cleanup changed a command chain or lost its shadow.");

        var shell = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        var transforms = shell.GetComponentsInChildren<RectTransform>(true);
        if (transforms.Any(rect => rect.name == "ProgramRequests" || rect.name == "Example"))
            throw new InvalidOperationException("The shell still contains request controls or the Example button.");

        var toggle = transforms.Single(rect => rect.name == "ShowMapSelections");
        if (toggle.anchorMin != Vector2.one || toggle.anchorMax != Vector2.one || toggle.pivot != Vector2.one
            || toggle.anchoredPosition != new Vector2(-10, -10))
            throw new InvalidOperationException("The selection toggle is not attached to the upper-right corner.");

        return "PASS: request blocks and UI removed, existing programs migrated, selection toggle anchored top-right.";
    }

    public static string[] Run()
    {
        if (UnityEditor.EditorApplication.isPlaying)
            throw new System.Exception("Only Edit Mode is allowed.");

        UBlockly.Blockly.Dispose();
        UBlockly.Blockly.Init();

        var results = new System.Collections.Generic.List<string>();
        var workspace = new UBlockly.Workspace();
        try
        {
            string fixture = System.IO.Path.Combine(UnityEngine.Application.dataPath, "../../Tools/Verification/BlockCompiler/NestedProgram.xml");
            UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(System.IO.File.ReadAllText(fixture)), workspace);
            string roundtrip = UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(workspace));
            Sprint2.Programming.Model.RobotProgram compiled;
            Sprint2.Programming.Compilation.CompilationError error;
            if (!Sprint2.Programming.Compilation.BlockProgramCompiler.TryCompile(roundtrip, out compiled, out error))
                throw new System.Exception("UBlockly roundtrip: " + error.Message);

            if (compiled.States.Count != 2 || compiled.InitialState.Name != "Начало")
                throw new System.Exception("UBlockly roundtrip lost states.");
        }
        finally
        {
            workspace.Dispose();
        }
        results.Add("Real UBlockly XML roundtrip compiles.");

        var settings = UBlockly.BlockResMgr.Get();
        foreach (string type in UBlockly.BlockFactory.Instance.GetAllBlockDefinitions().Keys)
        {
            var prefab = settings.LoadBlockViewPrefab(type);
            if (prefab == null)
                throw new System.Exception("Missing block prefab: " + type);
            foreach (var component in prefab.GetComponentsInChildren<UnityEngine.Component>(true))
                if (component == null)
                    throw new System.Exception("Missing script in block prefab: " + type);
        }
        results.Add("Every block definition has a saved prefab with no missing scripts.");

        foreach (string retired in new[] { "unit_start", "unit_forward", "unit_move" })
            if (UBlockly.BlockFactory.Instance.GetAllBlockDefinitions().ContainsKey(retired))
                throw new System.Exception("Retired definition remains: " + retired);
        results.Add("Retired Start and cell/directional movement definitions are absent.");

        var saveType = typeof(Sprint2.Programming.NativeProgrammingEditor).Assembly.GetType("Sprint2.Programming.BlockProgramSave");
        var emptyXml = (string)saveType.GetField("Empty").GetRawConstantValue();
        var emptyWorkspace = new UBlockly.Workspace();
        try
        {
            UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(emptyXml), emptyWorkspace);
            string xml = UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(emptyWorkspace));
            Sprint2.Programming.Model.RobotProgram empty;
            Sprint2.Programming.Compilation.CompilationError error;
            if (!Sprint2.Programming.Compilation.BlockProgramCompiler.TryCompile(xml, out empty, out error)
                || !object.ReferenceEquals(empty.InitialState, empty.DefaultState))
                throw new System.Exception("New empty document failed its UBlockly roundtrip.");
        }
        finally
        {
            emptyWorkspace.Dispose();
        }
        results.Add("New empty document preserves both state markers through UBlockly.");
        return results.ToArray();
    }
}


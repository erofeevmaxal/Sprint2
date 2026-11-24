using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Sprint2.Programming;
using Sprint2.Programming.Compilation;
using UBlockly;
using UnityEditor;

public static class ShootingBlockChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        Blockly.Dispose();
        Blockly.Init();
        Check(!BlockFactory.Instance.GetAllBlockDefinitions().ContainsKey("unit_shooting_range"), "Range block remains registered.");
        var resources = new SerializedObject(BlockResMgr.Get()).FindProperty("m_BlockViewPrefabs");
        for (int i = 0; i < resources.arraySize; i++)
            Check(resources.GetArrayElementAtIndex(i).FindPropertyRelative("IndexName").stringValue != "unit_shooting_range",
                "The old range prefab remains registered.");

        const string legacy = "<xml><block type='unit_state'><field name='NAME'>Start</field><field name='INITIAL'>TRUE</field>" +
            "<field name='DEFAULT'>TRUE</field><next><block type='unit_shooting_range'><next><block type='unit_shooting_range'>" +
            "<next><block type='unit_start_shooting' id='kept'><mutation inputs='RANGE,TARGET'/>" +
            "<value name='RANGE'><block type='unit_int'><field name='VALUE'>3</field></block></value>" +
            "<value name='TARGET'><block type='unit_map_point'><field name='POINT'>1;2|Target</field></block></value>" +
            "<next><block type='unit_shoot_target'><mutation inputs='RANGE'/>" +
            "<value name='RANGE'><block type='unit_int'><field name='VALUE'>5</field></block></value>" +
            "<value name='TARGET'><block type='unit_self'/></value></block></next>" +
            "</block></next></block></next></block></next></block></xml>";
        var type = typeof(NativeProgrammingEditor).Assembly.GetType("Sprint2.Programming.BlockProgramSave", true);
        var json = new JObject { ["version"] = 3, ["programs"] = new JArray(legacy) }.ToString();
        var save = type.GetMethod("Read", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { json });
        string cleaned = ((string[])type.GetField("programs").GetValue(save))[0];
        Check(!cleaned.Contains("RANGE") && !cleaned.Contains("unit_shooting_range") && cleaned.Contains("kept"),
            "Migration retained range controls or lost a following command.");
        Check(BlockProgramCompiler.TryCompile(cleaned, out var program, out var error), error?.Message);
        Check(program.InitialState.Body.Commands.Count == 2, "Migration lost a shooting command in a consecutive chain.");

        var workspace = new Workspace();
        try
        {
            UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(cleaned), workspace);
            Check(workspace.BlockDB.Values.All(block => block.GetInput("RANGE") == null), "Range input reappeared after loading.");
            var roundtrip = UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(workspace));
            Check(BlockProgramCompiler.TryCompile(roundtrip, out _, out error), error?.Message);
        }
        finally { workspace.Dispose(); }
        return "PASS: no range definition or registered prefab; saved consecutive range commands removed while preserving targets and following commands; Blockly roundtrip compiles without range inputs.";
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }
}

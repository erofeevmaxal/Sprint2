using System;
using System.Reflection;
using Sprint2.Editor;
using UBlockly;
using UnityEditor;

public static class PrepareRepeat
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode required.");

        AssetDatabase.Refresh();
        Blockly.Dispose();
        Blockly.Init();
        var workspace = new Workspace();
        try
        {
            typeof(ProgrammingBlocksSetup).GetMethod("SaveBlock", BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, new object[] { workspace, "unit_repeat" });
            AssetDatabase.SaveAssets();
        }
        finally { workspace.Dispose(); }

        return "Saved the existing repeat block prefab with a mode dropdown. No Play Mode.";
    }
}

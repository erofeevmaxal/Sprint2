using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Sprint2.Programming;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;

public static class SavedBlockViewChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode required.");

        int programs = 0;
        int blocks = 0;
        foreach (string name in ProgramStorage.Names())
        {
            var saved = JObject.Parse(ProgramStorage.Load(name));
            foreach (var program in (JArray)saved["programs"])
            {
                blocks += CheckViews((string)program);
                programs++;
            }
        }

        blocks += CheckViews("<xml><block type='unit_repeat'><mutation mode='CONDITION' count='7'/><field name='MODE'>CONDITION</field><value name='CONDITION'><block type='unit_bool'><field name='VALUE'>FALSE</field></block></value></block></xml>");
        return "PASS: loaded views for " + programs + " saved program slots and conditional repeat; " + blocks
            + " blocks bound without mismatched inputs. Existing save files unchanged. No Play Mode.";
    }

    private static int CheckViews(string xml)
    {
        var previousWorkspace = BlocklyUI.WorkspaceView;
        var previousCanvas = BlocklyUI.UICanvas;
        var root = PrefabUtility.LoadPrefabContents("Assets/Game/Prefabs/ProgrammingEditor.prefab");
        var view = root.GetComponentInChildren<WorkspaceView>(true);
        try
        {
            typeof(WorkspaceView).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
            Xml.DomToWorkspace(Xml.TextToDom(xml), view.Workspace);
            view.BuildViews();
            foreach (var block in view.Workspace.BlockDB.Values)
            {
                var blockView = view.GetBlockView(block);
                if (blockView == null) throw new Exception("Missing view: " + block.Type);
                var inputs = blockView.GetInputViews();
                if (inputs.Count != block.InputList.Count || inputs.Any(input => !block.InputList.Contains(input.Input)))
                    throw new Exception("Input mismatch: " + block.Type);
            }
            return view.Workspace.BlockDB.Count;
        }
        finally
        {
            view.Dispose();
            BlocklyUI.WorkspaceView = previousWorkspace;
            BlocklyUI.UICanvas = previousCanvas;
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

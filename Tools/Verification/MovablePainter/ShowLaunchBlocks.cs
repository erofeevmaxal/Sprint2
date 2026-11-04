using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class ShowLaunchBlocks
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        AssetDatabase.Refresh();
        Blockly.Dispose();
        Blockly.Init();
        var workspace = new Workspace();
        try
        {
            foreach (string name in new[] { "unit_launch_object", "unit_launch_nearest" })
            {
                var view = BlockViewBuilder.BuildBlockView(workspace.NewBlock(name));
                try
                {
                    foreach (var label in view.GetComponentsInChildren<Text>(true))
                    {
                        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                        label.color = new Color(0.11f, 0.17f, 0.10f);
                    }
                    PrefabUtility.SaveAsPrefabAsset(view, "Assets/Game/Programming/Blocks/Prefabs/" + view.name + ".prefab");
                }
                finally { Object.DestroyImmediate(view); }
            }
            var toolbox = JObject.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Programming/Blocks/toolbox.json").text);
            var category = toolbox["BlockCategoryList"].Single(item => (string)item["CategoryName"] == "unit");
            if ((string)category["BlockList"][0] != "unit_launch_object" || (string)category["BlockList"][1] != "unit_launch_nearest")
                throw new Exception("Launch blocks must be first in Commands.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Programming/Blocks/Prefabs/Block_unit_launch_object.prefab");
            if (!prefab.GetComponentsInChildren<Text>(true).Any(label => label.text.Contains("кружок")))
                throw new Exception("Saved block must explicitly name the circle.");
            AssetDatabase.SaveAssets();
            return "PASS: circle launch and nearest-circle launch are the first two blocks in Commands; saved launch label explicitly names the circle. No game was started.";
        }
        finally { workspace.Dispose(); }
    }
}

using System;
using Sprint2.Editor;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;

public static class PreparePaintBlocks
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");

        Blockly.Dispose();
        Blockly.Init();
        var resources = BlockResMgr.Get();
        var workspace = new Workspace();
        try
        {
            foreach (string type in new[] { "unit_launch_cannon", "unit_building_available" })
            {
                var view = BlockViewBuilder.BuildBlockView(workspace.NewBlock(type));
                try
                {
                    typeof(ProgrammingBlocksSetup).Assembly.GetType("Sprint2.Editor.ProgrammingBlockAppearance")
                        .GetMethod("Configure", System.Reflection.BindingFlags.Static |
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
                            null, new[] { typeof(GameObject) }, null)
                        .Invoke(null, new object[] { view });
                    var prefab = PrefabUtility.SaveAsPrefabAsset(view,
                        "Assets/Game/Programming/Blocks/Prefabs/Block_" + type + ".prefab");
                    resources.AddBlockViewPrefab(prefab);
                }
                finally { UnityEngine.Object.DestroyImmediate(view); }
            }
        }
        finally { workspace.Dispose(); }

        EditorUtility.SetDirty(resources);
        AssetDatabase.SaveAssets();
        return "Saved and registered cannon control and building distance block prefabs. No Play Mode.";
    }
}

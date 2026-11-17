using System;
using System.IO;
using System.Linq;
using Sprint2.Editor;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class FinishWalls
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        ArenaNavigationAssets.Rebuild();
        Blockly.Dispose();
        Blockly.Init();
        var workspace = new Workspace();
        try
        {
            var view = BlockViewBuilder.BuildBlockView(workspace.NewBlock("unit_kind_value"));
            try
            {
                foreach (var label in view.GetComponentsInChildren<Text>(true))
                {
                    label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    label.color = new Color(0.11f, 0.17f, 0.10f);
                }
                var appearance = typeof(ArenaNavigationAssets).Assembly.GetType("Sprint2.Editor.ProgrammingBlockAppearance");
                appearance.GetMethod("Configure", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic,
                    null, new[] { typeof(GameObject) }, null).Invoke(null, new object[] { view });
                var prefab = PrefabUtility.SaveAsPrefabAsset(view, "Assets/Game/Programming/Blocks/Prefabs/Block_unit_kind_value.prefab");
                var settings = BlockResMgr.Get();
                settings.AddBlockViewPrefab(prefab);
                EditorUtility.SetDirty(settings);
            }
            finally { Object.DestroyImmediate(view); }
        }
        finally { workspace.Dispose(); }
        AssetDatabase.SaveAssets();
        return "Saved navigation including all wall shapes, dynamic navigation floor, and object-kind dropdown with Wall. No game was started.";
    }
}

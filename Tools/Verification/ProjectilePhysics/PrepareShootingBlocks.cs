using System;
using System.Reflection;
using Sprint2.Editor;
using UBlockly;
using UnityEditor;
using UnityEngine;

public static class PrepareShootingBlocks
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
        Blockly.Dispose();
        Blockly.Init();
        var workspace = new Workspace();
        try
        {
            var save = typeof(ProgrammingBlocksSetup).GetMethod("SaveBlock", BindingFlags.Static | BindingFlags.NonPublic);
            foreach (var type in new[] { "unit_shoot_target", "unit_start_shooting" })
                save.Invoke(null, new object[] { workspace, type });

            var resources = BlockResMgr.Get();
            resources.ClearBlockViewPrefabs();
            foreach (var type in BlockFactory.Instance.GetAllBlockDefinitions().Keys)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Game/Programming/Blocks/Prefabs/Block_" + type + ".prefab");
                if (prefab != null) resources.AddBlockViewPrefab(prefab);
            }
            EditorUtility.SetDirty(resources);
            AssetDatabase.SaveAssets();
            AssetDatabase.ForceReserializeAssets(new[]
            {
                "Assets/Game/Robots/Shooting/Configuration/RobotShooting.asset",
                "Assets/Game/WorldObjects/StationaryPOI/Cannon/Cannon.prefab"
            });
        }
        finally { workspace.Dispose(); }
        return "Saved target and continuous shooting blocks without range inputs; retired range block is not registered.";
    }
}

using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Sprint2.Programming;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Walls;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class PrepareRobotShooting
{
    private const string Folder = "Assets/Game/Robots/Shooting/";

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        Directory.CreateDirectory(Folder + "Prefabs");
        AssetDatabase.Refresh();
        string bulletPath = Folder + "Prefabs/RobotBullet.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(bulletPath) == null)
            AssetDatabase.CopyAsset("Assets/Game/WorldObjects/StationaryPOI/Cannon/Prefabs/PaintDrop.prefab", bulletPath);
        var bullet = PrefabUtility.LoadPrefabContents(bulletPath);
        try
        {
            bullet.name = "RobotBullet";
            if (bullet.GetComponent<RobotBulletAuthoring>() == null) bullet.AddComponent<RobotBulletAuthoring>();
            PrefabUtility.SaveAsPrefabAsset(bullet, bulletPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(bullet); }

        string configPath = Folder + "Configuration/RobotShooting.asset";
        var config = AssetDatabase.LoadAssetAtPath<RobotShootingConfig>(configPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<RobotShootingConfig>();
            AssetDatabase.CreateAsset(config, configPath);
        }
        config.BulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(bulletPath);
        EditorUtility.SetDirty(config);

        int robots = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab.GetComponentInChildren<RobotBodyAuthoring>(true) == null) continue;
            var contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (var body in contents.GetComponentsInChildren<RobotBodyAuthoring>(true))
                {
                    body.ShootingConfig = config;
                    robots++;
                }
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        // Save the new paint capacity beside mass on each existing figure prefab.
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/WorldObjects/Walls" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var contents = PrefabUtility.LoadPrefabContents(path);
            try { PrefabUtility.SaveAsPrefabAsset(contents, path); }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        Blockly.Dispose();
        Blockly.Init();
        var resources = BlockResMgr.Get();
        var workspace = new Workspace();
        resources.ClearBlockViewPrefabs();
        try
        {
            foreach (string type in BlockFactory.Instance.GetAllBlockDefinitions().Keys)
            {
                string path = "Assets/Game/Programming/Blocks/Prefabs/Block_" + type + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || type == "unit_kind_value")
                {
                    var view = BlockViewBuilder.BuildBlockView(workspace.NewBlock(type));
                    try
                    {
                        foreach (var label in view.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                        {
                            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                            label.color = new Color(0.11f, 0.17f, 0.10f);
                        }
                        prefab = PrefabUtility.SaveAsPrefabAsset(view, path);
                    }
                    finally { Object.DestroyImmediate(view); }
                }
                resources.AddBlockViewPrefab(prefab);
            }
        }
        finally { workspace.Dispose(); }
        EditorUtility.SetDirty(resources);
        AssetDatabase.SaveAssets();

        // Install only robot 2's demonstration; keep robot 1 and a backup of the draft.
        const string saveName = "Автосохранение-0";
        string previous = ProgramStorage.Load(saveName);
        string artifacts = Path.GetFullPath("../Tools/Verification/RobotShooting/Artifacts");
        Directory.CreateDirectory(artifacts);
        var draft = previous == "null" ? new JObject
        {
            ["version"] = 3,
            ["programs"] = new JArray("<xml><block type='unit_state'><field name='NAME'>Основное</field><field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field></block></xml>", ProgramExamples.PaintFigureBlocks)
        } : JObject.Parse(previous);
        string backup = Path.Combine(artifacts, "programs-before.json");
        if (!File.Exists(backup)) File.WriteAllText(backup, previous);
        ((JArray)draft["programs"])[1] = ProgramExamples.PaintFigureBlocks;
        ProgramStorage.Save(saveName, draft.ToString());
        return "Saved bullet prefab, robot config, " + robots + " robot prefab settings, command block prefabs, figure capacities, and robot 2 draft. No Play Mode.";
    }
}

using System;
using System.Linq;
using System.Reflection;
using Sprint2.Arena.Spawning;
using Sprint2.Equipment;
using Sprint2.Programming.Compilation;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Capture;
using Sprint2.WorldObjects.Discs;
using Sprint2.WorldObjects.LaserCannon;
using Sprint2.WorldObjects.Mortar;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AssetChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        const string pools = "Assets/Game/Arena/Spawning/Pools/";
        var pickups = AssetDatabase.LoadAssetAtPath<SpawnPrefabPool>(pools + "ModulePool.asset");
        Check(pickups.Prefabs.Length == 8 && pickups.Prefabs.All(p => p != null), "Wrong pickup pool.");
        Check(pickups.Prefabs.Select(p => p.GetComponent<ModulePickupAuthoring>().Kind).Distinct().Count() == 8,
            "Pickup kinds are duplicated.");
        foreach (var prefab in pickups.Prefabs)
        {
            var sprite = prefab.GetComponent<SpriteRenderer>().sprite;
            var kind = prefab.GetComponent<ModulePickupAuthoring>().Kind;
            Check(sprite != null && sprite.name == kind.ToString() &&
                AssetDatabase.GetAssetPath(sprite) == "Assets/Art/Upgrades.png", "Pickup art mapping is wrong.");
            Check(prefab.GetComponent<UnityEngine.SphereCollider>() != null, "Pickup has no collider.");
            string block = "<xml><block type='unit_state'><field name='NAME'>Main</field>" +
                "<field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field><next>" +
                "<block type='unit_create'><field name='NAME'>Upgrade</field>" +
                "<value name='VALUE'><block type='unit_ability_kind_value'><field name='KIND'>" + kind +
                "</field></block></value></block></next></block></xml>";
            Check(BlockProgramCompiler.TryCompile(block, out _, out var error), error?.Message);
        }
        foreach (string old in new[] { "Builder", "Pusher", "Painter", "Dash" })
            Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Equipment/Prefabs/" + old + "Module.prefab") == null,
                "Old pickup was not removed.");
        var poi = AssetDatabase.LoadAssetAtPath<SpawnPrefabPool>(pools + "StationaryPoiPool.asset");
        var expected = new[] { BuildingKind.Cannon, BuildingKind.LaserCannon, BuildingKind.DiscLauncher,
            BuildingKind.Generator, BuildingKind.Mortar, BuildingKind.Beacon };
        Check(poi.Prefabs.Select(p => p.GetComponent<WorldObjectAuthoring>().Building).OrderBy(k => k)
            .SequenceEqual(expected.OrderBy(k => k)), "Wrong building pool.");
        Check(poi.Prefabs.All(p => p.GetComponent<BuildingCaptureAuthoring>().Config != null), "Missing building capture config.");
        var source = poi.Prefabs.Single(p => p.GetComponent<WorldObjectAuthoring>().Building == BuildingKind.Generator)
            .GetComponent<PaintSourceAuthoring>().Config;
        var baseSource = AssetDatabase.LoadAssetAtPath<PaintSourceConfig>("Assets/Game/WorldObjects/PlayerBase/PaintSourceConfig.asset");
        Check(source.Capacity == baseSource.Capacity && source.RefillPerSecond > 0 && source.RefillPerSecond < baseSource.RefillPerSecond,
            "Generator does not have base-like storage and lower regeneration.");
        CheckBaking();
        return "Passed: eight atlas sprites correctly assigned to eight unique pickup prefabs; removed old prefabs; all upgrade enum values compile in programs; six exact building pool entries; generator config; full WorldObjects SubScene baking includes all upgrades, laser beam transform, mortar shell and ordinary physics disc prefab. No Play Mode.";
    }

    static void CheckBaking()
    {
        const string path = "Assets/Game/Scenes/WorldObjects.unity";
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            using var store = new BlobAssetStore(128);
            using var world = new World("Passive buildings asset baking", WorldFlags.Conversion);
            var assembly = typeof(Baker<>).Assembly;
            var settings = Activator.CreateInstance(assembly.GetType("Unity.Entities.BakingSettings", true));
            settings.GetType().GetProperty("BlobAssetStore").SetValue(settings, store);
            assembly.GetType("Unity.Entities.BakingUtility", true).GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { world, scene.GetRootGameObjects(), settings });
            var manager = world.EntityManager;
            using var upgrades = manager.CreateEntityQuery(new EntityQueryDesc
                { All = new[] { ComponentType.ReadOnly<ModulePickup>() }, Options = EntityQueryOptions.IncludePrefab });
            using var kinds = upgrades.ToComponentDataArray<ModulePickup>(Allocator.Temp);
            Check(kinds.Select(k => k.Kind).Distinct().Count() == 8, "Some upgrade prefabs were not baked.");
            using var lasers = manager.CreateEntityQuery(new EntityQueryDesc
                { All = new[] { ComponentType.ReadOnly<LaserLauncher>() }, Options = EntityQueryOptions.IncludePrefab });
            using var laserData = lasers.ToComponentDataArray<LaserLauncher>(Allocator.Temp);
            Check(laserData.Length == 1 && manager.HasComponent<LaserBeam>(laserData[0].BeamPrefab) &&
                manager.HasComponent<Unity.Transforms.PostTransformMatrix>(laserData[0].BeamPrefab),
                "Laser references were not baked. Count=" + laserData.Length + "; " +
                string.Join("; ", laserData.Select(laser => laser.BeamPrefab + " Beam=" + manager.HasComponent<LaserBeam>(laser.BeamPrefab) +
                    " Matrix=" + manager.HasComponent<Unity.Transforms.PostTransformMatrix>(laser.BeamPrefab))));
            using var mortars = manager.CreateEntityQuery(new EntityQueryDesc
                { All = new[] { ComponentType.ReadOnly<MortarLauncher>() }, Options = EntityQueryOptions.IncludePrefab });
            using var mortarData = mortars.ToComponentDataArray<MortarLauncher>(Allocator.Temp);
            Check(mortarData.Length == 1 && manager.HasComponent<MortarShell>(mortarData[0].ShellPrefab), "Mortar reference was not baked.");
            using var discs = manager.CreateEntityQuery(new EntityQueryDesc
                { All = new[] { ComponentType.ReadOnly<DiscLauncher>() }, Options = EntityQueryOptions.IncludePrefab });
            using var discData = discs.ToComponentDataArray<DiscLauncher>(Allocator.Temp);
            Check(discData.Length == 1 && manager.HasComponent<Wall>(discData[0].FigurePrefab) &&
                manager.HasComponent<Unity.Physics.PhysicsVelocity>(discData[0].FigurePrefab) &&
                manager.HasComponent<Unity.Physics.PhysicsCollider>(discData[0].FigurePrefab), "Disc is not a baked ordinary physics figure.");
            using var captured = manager.CreateEntityQuery(new EntityQueryDesc
                { All = new[] { ComponentType.ReadOnly<BuildingCaptureThreshold>() }, Options = EntityQueryOptions.IncludePrefab });
            Check(captured.CalculateEntityCount() == 6, "One of the six buildings cannot be captured.");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

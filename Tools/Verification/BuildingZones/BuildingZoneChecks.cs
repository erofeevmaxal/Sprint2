using System;
using System.Linq;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Composition;
using Sprint2.Presentation.Affiliation;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Capture;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildingZoneChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        CheckBaking();
        CheckCapture();
        return "PASS: five 8x8 zones bake with visible white borders; bases have their spawn colors and no zones. Cell bounds, neutral counts, 70% threshold, recoloring, ownership retention, empty zones, independent building thresholds and composition verified. No game launched.";
    }

    private static void CheckBaking()
    {
        const string path = "Assets/Game/Scenes/WorldObjects.unity";
        var scene = SceneManager.GetSceneByPath(path);
        bool loaded = scene.IsValid() && scene.isLoaded;
        if (!loaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var points = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>()).ToArray();
            foreach (var point in points)
            {
                var zone = point.GetComponent<BuildingZoneAuthoring>();
                if (point.Type == WorldObjectType.PlayerBase)
                {
                    Check(zone == null, "Base has a zone.");
                    Check(point.Color == (point.transform.position.x < 0 ? AffiliationColor.Blue : AffiliationColor.Red), "Wrong base color.");
                    continue;
                }
                Check(zone != null && zone.Config != null && zone.Config.SideCells == 8, "Missing zone config.");
                zone.SendMessage("Update");
                Check(zone.Border.sharedMesh == zone.Config.BorderMesh, "Missing border mesh.");
                Check(zone.Border.sharedMesh.vertexCount == 8, "Invalid border geometry.");
                var renderer = zone.Border.GetComponent<MeshRenderer>();
                Check(renderer.enabled && renderer.sharedMaterial.GetColor("_BaseColor") == Color.white, "Border is not white.");
                var position = point.transform.position;
                var minimum = ZoneBounds.Minimum(new float2(position.x, position.y), 8);
                Check(math.distance(new float2(position.x, position.y), (float2)minimum + 4) < 0.001f,
                    "Spawn point is not centered in its zone.");
                Check(Vector3.Distance(zone.Border.transform.position, new Vector3(minimum.x + 4, minimum.y + 4, -0.15f)) < 0.001f,
                    "Visible border differs from counted cells.");
            }

            using var store = new BlobAssetStore(128);
            using var world = new World("Zone baking check", WorldFlags.Conversion);
            var assembly = typeof(Baker<>).Assembly;
            var settingsType = assembly.GetType("Unity.Entities.BakingSettings", true);
            var settings = Activator.CreateInstance(settingsType);
            settingsType.GetProperty("BlobAssetStore").SetValue(settings, store);
            assembly.GetType("Unity.Entities.BakingUtility", true)
                .GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { world, scene.GetRootGameObjects(), settings });

            var manager = world.EntityManager;
            using var zones = manager.CreateEntityQuery(typeof(BuildingZone), typeof(SpawnPoint));
            Check(zones.CalculateEntityCount() == 5, "Expected five zone entities.");
            using var parts = manager.CreateEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<ColorSpriteSet>() },
                Options = EntityQueryOptions.IncludePrefab | EntityQueryOptions.IncludeDisabledEntities
            });
            var pool = AssetDatabase.LoadAssetAtPath<SpawnPrefabPool>("Assets/Game/Arena/Spawning/Pools/DefaultSpawnPool.asset");
            int expectedParts = pool.Prefabs.Sum(prefab => prefab.GetComponentsInChildren<ColorSpritesAuthoring>(true).Length);
            Check(expectedParts > 0 && parts.CalculateEntityCount() == expectedParts,
                "Baking lost building color parts: expected " + expectedParts + ", got " + parts.CalculateEntityCount());
            using var palettes = parts.ToComponentDataArray<ColorSpriteSet>(Allocator.Temp);
            foreach (var palette in palettes)
                Check(manager.HasComponent<ColorAffiliation>(palette.ColorSource), "Part lost its building color source.");
            world.GetOrCreateSystemManaged<InitialWorldSpawnSystem>().Update();
            using var entities = zones.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                var point = manager.GetComponentData<SpawnPoint>(entity);
                Check(manager.HasComponent<BuildingCaptureThreshold>(point.SpawnedEntity), "Spawned building lost threshold config.");
                Check(manager.GetComponentData<BuildingCaptureThreshold>(point.SpawnedEntity).RequiredPercent == 70, "Wrong threshold.");
            }
            using var pointQuery = manager.CreateEntityQuery(typeof(SpawnPoint));
            using var pointEntities = pointQuery.ToEntityArray(Allocator.Temp);
            foreach (var entity in pointEntities)
            {
                var point = manager.GetComponentData<SpawnPoint>(entity);
                if (point.Type != WorldObjectType.PlayerBase) continue;
                Check(!manager.HasComponent<BuildingZone>(entity), "Base received baked zone.");
                Check(manager.GetComponentData<ColorAffiliation>(point.SpawnedEntity).Color == point.Color, "Base lost spawn color.");
                Check(!manager.HasComponent<BuildingCaptureThreshold>(point.SpawnedEntity), "Base became capturable.");
            }
        }
        finally
        {
            if (!loaded) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void CheckCapture()
    {
        using var world = new World("Zone capture check");
        var manager = world.EntityManager;
        var building = manager.CreateEntity(typeof(ColorAffiliation), typeof(BuildingCaptureThreshold));
        manager.SetComponentData(building, new ColorAffiliation { Color = AffiliationColor.Neutral });
        manager.SetComponentData(building, new BuildingCaptureThreshold { RequiredPercent = 70 });
        var zone = manager.CreateEntity(typeof(BuildingZone), typeof(SpawnPoint));
        manager.SetComponentData(zone, new SpawnPoint { SpawnedEntity = building });
        manager.SetComponentData(zone, new BuildingZone { Minimum = new int2(-4), SideCells = 8 });
        var cells = new Entity[64];
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
            manager.SetComponentData(cells[i], new ArenaCell { Coordinate = new int2(i % 8 - 4, i / 8 - 4) });
        }
        var outside = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
        manager.SetComponentData(outside, new ArenaCell { Coordinate = new int2(4, 0) });
        manager.SetComponentData(outside, new CellOwner { Value = TerritoryOwner.Red });

        var count = world.GetOrCreateSystemManaged<ZoneCellCountSystem>();
        var capture = world.GetOrCreateSystemManaged<BuildingCaptureSystem>();
        Paint(manager, cells, 44, TerritoryOwner.Blue);
        count.Update();
        capture.Update();
        var stats = manager.GetComponentData<BuildingZone>(zone);
        Check(stats.BlueCells == 44 && stats.NeutralCells == 20 && stats.RedCells == 0 && stats.TotalCells == 64, "Wrong cell counts or bounds.");
        Check(manager.GetComponentData<ColorAffiliation>(building).Color == AffiliationColor.Neutral, "Captured below 70%.");

        Paint(manager, cells, 45, TerritoryOwner.Blue);
        count.Update();
        capture.Update();
        Check(manager.GetComponentData<ColorAffiliation>(building).Color == AffiliationColor.Blue, "45/64 did not capture.");
        Paint(manager, cells, 45, TerritoryOwner.Red);
        count.Update();
        capture.Update();
        Check(manager.GetComponentData<ColorAffiliation>(building).Color == AffiliationColor.Red, "Recapture failed.");
        Paint(manager, cells, 0, TerritoryOwner.Blue);
        count.Update();
        capture.Update();
        Check(manager.GetComponentData<ColorAffiliation>(building).Color == AffiliationColor.Red, "Ownership not retained.");

        manager.SetComponentData(building, new BuildingCaptureThreshold { RequiredPercent = 80 });
        Paint(manager, cells, 45, TerritoryOwner.Blue);
        count.Update();
        capture.Update();
        Check(manager.GetComponentData<ColorAffiliation>(building).Color == AffiliationColor.Red, "Individual threshold ignored.");
        manager.SetComponentData(zone, new BuildingZone { Minimum = new int2(100), SideCells = 8 });
        count.Update();
        capture.Update();
        Check(manager.GetComponentData<BuildingZone>(zone).TotalCells == 0, "Empty zone has cells.");
        Check(manager.GetComponentData<ColorAffiliation>(building).Color == AffiliationColor.Red, "Empty zone changed owner.");

        var scenes = world.GetOrCreateSystemManaged<Unity.Scenes.SceneSystemGroup>();
        world.GetOrCreateSystemManaged<InitializationSystemGroup>().AddSystemToUpdateList(scenes);
        SimulationComposition.Install(world);
        var systems = world.GetExistingSystemManaged<RobotSimulationGroup>().ManagedSystems.ToArray();
        Check(Array.IndexOf(systems, count) < Array.IndexOf(systems, capture), "Wrong zone system order.");
        Check(Array.IndexOf(systems, capture) >= 0, "Capture system missing from composition.");
    }

    private static void Paint(EntityManager manager, Entity[] cells, int count, TerritoryOwner color)
    {
        for (int i = 0; i < cells.Length; i++)
            manager.SetComponentData(cells[i], new CellOwner { Value = i < count ? color : TerritoryOwner.Neutral });
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

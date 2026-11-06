using System;
using System.Linq;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena.Spawning;
using Sprint2.Composition;
using Sprint2.WorldObjects;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Scenes;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WorldSpawnChecks
{
    private const string ScenePath = "Assets/Game/Scenes/WorldObjects.unity";
    private const string PoolPath = "Assets/Game/Arena/Spawning/Pools/DefaultSpawnPool.asset";

    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        CheckSavedAssets();
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasLoaded = scene.IsValid() && scene.isLoaded;
        if (!wasLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var arena = scene.GetRootGameObjects().Single(root => root.name == "Arena");
            Check(PrefabUtility.IsPartOfPrefabInstance(arena), "Arena lost its prefab instance.");
            Check(scene.GetRootGameObjects().All(root => root.name != "ArenaPhysics"), "Separate stale arena physics must not exist.");
            Check(arena.GetComponentsInChildren<Sprint2.Arena.ArenaCollisionAuthoring>().Length == 9,
                "Each visible wall must own its collider authoring.");
            Check(scene.GetRootGameObjects().All(root =>
                root.GetComponentsInChildren<Sprint2.Presentation.Robots.RobotEntityView>().Length == 0
                && root.GetComponentsInChildren<Sprint2.Robots.RobotBodyAuthoring>().Length == 0),
                "Robots must not be in the arena and spawn-point scene.");
            var points = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>()).ToArray();
            Check(points.Length == 7, "Expected seven authored points.");
            Check(points.Count(point => point.Type == WorldObjectType.PlayerBase) == 2, "Expected two base points.");
            Check(points.Count(point => point.Type == WorldObjectType.StationaryPoi) == 5, "Expected five stationary POI points.");
            Check(points.All(point => PrefabUtility.IsPartOfPrefabInstance(point)), "Spawn point lost its prefab.");
            foreach (var point in points)
            {
                Check(point.transform.parent == null, "Spawn points must use scene-space transforms.");
                Check(point.transform.position.z == 0, "Spawn point left the XY plane.");
                Check(point.Color == (point.Type == WorldObjectType.PlayerBase
                    ? (point.transform.position.x < 0 ? AffiliationColor.Blue : AffiliationColor.Red)
                    : AffiliationColor.Neutral), "Wrong point color.");
            }

            using var store = new BlobAssetStore(128);
            using var world = new World("Edit-mode world-object baking", WorldFlags.Conversion);
            Bake(world, scene, store);
            var manager = world.EntityManager;
            using var poolQuery = manager.CreateEntityQuery(typeof(SpawnPoolEntry));
            using var pointQuery = manager.CreateEntityQuery(typeof(SpawnPoint), typeof(LocalTransform));
            using var objectQuery = manager.CreateEntityQuery(typeof(WorldObject), typeof(ColorAffiliation), typeof(PhysicsCollider));
            Check(poolQuery.CalculateEntityCount() == 1, "Expected one baked pool.");
            Check(pointQuery.CalculateEntityCount() == 7, "Baking lost spawn points.");
            Check(objectQuery.CalculateEntityCount() == 0, "Objects exist before initialization.");

            var authoring = scene.GetRootGameObjects().Select(root => root.GetComponent<SpawnPoolAuthoring>())
                .Single(value => value != null);
            Check(authoring.Config != null, "Spawn config is not assigned to the saved prefab.");
            var settingsEntity = poolQuery.GetSingletonEntity();
            Check(manager.GetComponentData<StartingSpawnSettings>(settingsEntity).SizeMultiplier == authoring.Config.SizeMultiplier,
                "Baking lost the configured size multiplier.");
            const float testMultiplier = 1.75f;
            manager.SetComponentData(settingsEntity, new StartingSpawnSettings { SizeMultiplier = testMultiplier });

            var pool = manager.GetBuffer<SpawnPoolEntry>(poolQuery.GetSingletonEntity());
            Check(pool.Length == 5, "Expected one base and four POI prefabs.");
            foreach (var entry in pool)
            {
                Check(manager.HasComponent<Prefab>(entry.Prefab), "Pool entry is not a baked prefab.");
                Check(manager.HasComponent<LocalTransform>(entry.Prefab), "Prefab has no placement transform.");
                Check(manager.GetComponentData<WorldObject>(entry.Prefab).Type == entry.Type, "Pool type differs from the object type.");
                Check(manager.HasComponent<PhysicsCollider>(entry.Prefab), "Prefab lost its static collider.");
                if (entry.Type == WorldObjectType.StationaryPoi)
                    Check(manager.HasComponent<SpriteRenderer>(entry.Prefab), "POI has no baked sprite companion.");
            }

            var spawner = world.GetOrCreateSystemManaged<InitialWorldSpawnSystem>();
            spawner.Update();
            Check(objectQuery.CalculateEntityCount() == 7, "Initialization did not spawn seven objects.");
            using var entities = pointQuery.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                var point = manager.GetComponentData<SpawnPoint>(entity);
                Check(manager.Exists(point.SpawnedEntity), "Deferred spawn reference was not remapped.");
                Check(manager.GetComponentData<WorldObject>(point.SpawnedEntity).Type == point.Type, "Spawned the wrong type.");
                Check(manager.GetComponentData<ColorAffiliation>(point.SpawnedEntity).Color == point.Color, "Color was not transferred.");
                var position = manager.GetComponentData<LocalTransform>(point.SpawnedEntity).Position;
                Check(math.all(position == manager.GetComponentData<LocalTransform>(entity).Position), "Wrong spawn position.");
                var forward = math.rotate(manager.GetComponentData<LocalTransform>(point.SpawnedEntity).Rotation, new float3(0, -1, 0));
                bool hasDirection = manager.GetComponentData<WorldObject>(point.SpawnedEntity).HasDirection;
                var expectedForward = !hasDirection ? new float2(0, -1)
                    : position.x < 0 ? new float2(1, 0)
                    : position.x > 0 ? new float2(-1, 0)
                    : new float2(0, 1);
                Check(math.dot(forward.xy, expectedForward) > 0.9999f,
                    "Only directional objects must face center; other prefabs must remain upright.");
                Check(math.abs(manager.GetComponentData<LocalTransform>(point.SpawnedEntity).Scale
                    - manager.GetComponentData<LocalTransform>(entity).Scale * testMultiplier) < 0.0001f,
                    "Spawned object did not receive the configured size multiplier.");
                Check(!manager.HasComponent<PhysicsVelocity>(point.SpawnedEntity), "Stationary object is dynamic.");
            }
            spawner.Update();
            Check(objectQuery.CalculateEntityCount() == 7, "Repeated initialization duplicated objects.");

            CheckComposition();
            return "PASS: arena and seven spawn points bake correctly; directional objects face center and other prefabs remain upright. Configured scaling, colors and one-time spawning are preserved. No game or physics loop was started.";
        }
        finally
        {
            if (!wasLoaded) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void CheckSavedAssets()
    {
        var main = SceneManager.GetSceneByPath("Assets/Game/Scenes/Main.unity");
        Check(main.IsValid() && main.isLoaded, "Main must be open.");
        var subScene = main.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SubScene>())
            .Single(value => value.SceneAsset != null && AssetDatabase.GetAssetPath(value.SceneAsset) == ScenePath);
        Check(subScene.AutoLoadScene, "WorldObjects is not auto-loaded.");
        Check(PrefabUtility.IsPartOfPrefabInstance(subScene), "SubScene root lost its prefab.");

        var pool = AssetDatabase.LoadAssetAtPath<SpawnPrefabPool>(PoolPath);
        Check(pool != null && pool.Prefabs.Length == 5, "Saved pool is incomplete.");
        foreach (var prefab in pool.Prefabs)
        {
            Check(prefab != null && prefab.GetComponent<WorldObjectAuthoring>() != null, "Invalid pool prefab.");
            string folder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(prefab)).Replace('\\', '/') + "/";
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>())
                foreach (var material in renderer.sharedMaterials)
                    Check(AssetDatabase.GetAssetPath(material).StartsWith(folder, StringComparison.Ordinal), "Object material is outside its folder.");
            var sprite = prefab.GetComponent<SpriteRenderer>();
            if (sprite != null)
                Check(AssetDatabase.GetAssetPath(sprite.sprite).StartsWith(folder, StringComparison.Ordinal), "Object sprite is outside its folder.");
        }
    }

    private static void CheckComposition()
    {
        using var world = new World("Edit-mode composition check");
        var scenes = world.GetOrCreateSystemManaged<SceneSystemGroup>();
        world.GetOrCreateSystemManaged<InitializationSystemGroup>().AddSystemToUpdateList(scenes);
        SimulationComposition.Install(world);
        var initialization = world.GetExistingSystemManaged<InitializationSystemGroup>();
        var group = world.GetExistingSystemManaged<WorldInitializationGroup>();
        Check(initialization.ManagedSystems.Contains(group), "World initialization group is not installed.");
        Check(group.ManagedSystems.Contains(world.GetExistingSystemManaged<InitialWorldSpawnSystem>()), "Spawner is not installed.");
        Check(!world.GetExistingSystemManaged<RobotActionsGroup>().ManagedSystems.Contains(group), "Spawning depends on match readiness.");
        var ordered = initialization.ManagedSystems.ToArray();
        Check(Array.IndexOf(ordered, scenes) < Array.IndexOf(ordered, group), "Spawning is ordered before scene loading.");
    }

    private static void Bake(World world, Scene scene, BlobAssetStore store)
    {
        var assembly = typeof(Baker<>).Assembly;
        var settingsType = assembly.GetType("Unity.Entities.BakingSettings", true);
        var settings = Activator.CreateInstance(settingsType);
        settingsType.GetProperty("BlobAssetStore").SetValue(settings, store);
        assembly.GetType("Unity.Entities.BakingUtility", true)
            .GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { world, scene.GetRootGameObjects(), settings });
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

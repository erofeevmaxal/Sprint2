using System;
using System.Linq;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena.Spawning;
using Sprint2.Presentation.Affiliation;
using Sprint2.Presentation.Robots;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Unity.Collections;
using Unity.Entities;
using Unity.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AffiliationChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        var arena = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        bool arenaWasLoaded = arena.IsValid() && arena.isLoaded;
        if (!arenaWasLoaded) arena = EditorSceneManager.OpenScene("Assets/Game/Scenes/WorldObjects.unity", OpenSceneMode.Additive);
        var simulation = SceneManager.GetSceneByPath("Assets/Game/Scenes/Simulation.unity");
        bool simulationWasLoaded = simulation.IsValid() && simulation.isLoaded;
        if (!simulationWasLoaded) simulation = EditorSceneManager.OpenScene("Assets/Game/Scenes/Simulation.unity", OpenSceneMode.Additive);

        try
        {
            using var store = new BlobAssetStore(128);
            using var world = new World("Edit-mode shared color affiliation", WorldFlags.Conversion);
            Bake(world, arena.GetRootGameObjects().Concat(simulation.GetRootGameObjects()).ToArray(), store);
            var manager = world.EntityManager;
            using var robots = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(ColorAffiliation));
            Check(robots.CalculateEntityCount() == 4, "Four robot bodies must have the shared color component.");
            using var robotEntities = robots.ToEntityArray(Allocator.Temp);
            foreach (var entity in robotEntities)
            {
                var identity = manager.GetComponentData<RobotIdentity>(entity);
                Check(manager.GetComponentData<ColorAffiliation>(entity).Color
                    == (identity.Player == 0 ? AffiliationColor.Blue : AffiliationColor.Red), "Wrong initial robot color.");
            }

            world.GetOrCreateSystemManaged<InitialWorldSpawnSystem>().Update();
            using var poolQuery = manager.CreateEntityQuery(typeof(SpawnPoolEntry));
            using var pool = manager.GetBuffer<SpawnPoolEntry>(poolQuery.GetSingletonEntity()).ToNativeArray(Allocator.Temp);
            foreach (var entry in pool)
                if (entry.Type == WorldObjectType.StationaryPoi) manager.Instantiate(entry.Prefab);

            using var spriteQuery = manager.CreateEntityQuery(typeof(ColorAffiliation), typeof(ColorSpriteSet), typeof(SpriteRenderer));
            using var sprites = spriteQuery.ToEntityArray(Allocator.Temp);
            Check(sprites.Length == 9, "Expected five spawned POIs plus all four deterministic palette samples.");
            var spriteSystem = world.GetOrCreateSystemManaged<AffiliationSpriteSystem>();
            var materialSystem = world.GetOrCreateSystemManaged<AffiliationMaterialSystem>();
            using var basesQuery = manager.CreateEntityQuery(typeof(ColorAffiliation), typeof(URPMaterialPropertyBaseColor));
            using var bases = basesQuery.ToEntityArray(Allocator.Temp);
            Check(bases.Length == 2, "Both bases must expose their color material.");

            foreach (var color in new[] { AffiliationColor.Neutral, AffiliationColor.Blue, AffiliationColor.Red, AffiliationColor.Neutral })
            {
                foreach (var entity in sprites) manager.SetComponentData(entity, new ColorAffiliation { Color = color });
                foreach (var entity in bases) manager.SetComponentData(entity, new ColorAffiliation { Color = color });
                spriteSystem.Update();
                materialSystem.Update();
                foreach (var entity in sprites)
                {
                    var palette = manager.GetComponentData<ColorSpriteSet>(entity);
                    Sprite expected = color == AffiliationColor.Blue ? palette.Blue.Value
                        : color == AffiliationColor.Red ? palette.Red.Value : palette.Neutral.Value;
                    Check(expected != null && manager.GetComponentObject<SpriteRenderer>(entity).sprite == expected,
                        "POI sprite did not follow shared color affiliation.");
                    Check(palette.Blue.Value != palette.Red.Value && palette.Neutral.Value != palette.Blue.Value,
                        "Distinct color images are not assigned.");
                }
                foreach (var entity in bases)
                {
                    var value = manager.GetComponentData<URPMaterialPropertyBaseColor>(entity).Value;
                    Check(value.w == 1 && (color == AffiliationColor.Red ? value.x > value.z : value.z > value.x),
                        "Base material did not follow affiliation.");
                }
            }

            CheckRobotPresentation(world, robotEntities.ToArray());
            return "PASS: buildings and four robots bake the same ColorAffiliation; all four POIs select neutral/blue/red sprite assets, bases change color, and the robot view switches idle/blink frames through the same ECS component while retaining its original controlling player. No game or physics loop was started.";
        }
        finally
        {
            if (!simulationWasLoaded) EditorSceneManager.CloseScene(simulation, true);
            if (!arenaWasLoaded) EditorSceneManager.CloseScene(arena, true);
        }
    }

    private static void CheckRobotPresentation(World world, Entity[] entities)
    {
        var previousWorld = World.DefaultGameObjectInjectionWorld;
        var root = PrefabUtility.LoadPrefabContents("Assets/Game/Arena/Assets/PlayerBases.prefab");
        var view = root.GetComponentsInChildren<RobotEntityView>().Single(value => value.Player == 0 && value.Slot == 0);
        var appearance = view.GetComponent<RobotIdleView>();
        var robot = entities.Single(entity =>
        {
            var identity = world.EntityManager.GetComponentData<RobotIdentity>(entity);
            return identity.Player == view.Player && identity.Slot == view.Slot;
        });
        try
        {
            World.DefaultGameObjectInjectionWorld = world;
            Invoke(view, "Awake");
            foreach (var color in new[] { AffiliationColor.Red, AffiliationColor.Neutral, AffiliationColor.Blue })
            {
                var palette = color == AffiliationColor.Blue ? appearance.Blue
                    : color == AffiliationColor.Red ? appearance.Red : appearance.Neutral;
                Check(palette.Idle != null && palette.Blink.Length == 12 && palette.Blink.All(sprite => sprite != null),
                    "Robot palette is incomplete.");
                typeof(RobotIdleView).GetField("frame", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(appearance, -1);
                world.EntityManager.SetComponentData(robot, new ColorAffiliation { Color = color });
                Invoke(view, "LateUpdate");
                Check(appearance.Renderer.sprite == palette.Idle, "Robot idle image still follows its controlling player.");
                Check(world.EntityManager.GetComponentData<RobotIdentity>(robot).Player == 0, "Changing color changed control.");

                typeof(RobotIdleView).GetField("frame", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(appearance, 5);
                appearance.SetColor(color);
                Check(appearance.Renderer.sprite == palette.Blink[5], "Robot lost its blink frame when changing color.");
            }
        }
        finally
        {
            Invoke(view, "OnDisable");
            World.DefaultGameObjectInjectionWorld = previousWorld;
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void Invoke(object target, string method) => target.GetType()
        .GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

    private static void Bake(World world, GameObject[] roots, BlobAssetStore store)
    {
        var assembly = typeof(Baker<>).Assembly;
        var settingsType = assembly.GetType("Unity.Entities.BakingSettings", true);
        var settings = Activator.CreateInstance(settingsType);
        settingsType.GetProperty("BlobAssetStore").SetValue(settings, store);
        assembly.GetType("Unity.Entities.BakingUtility", true)
            .GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { world, roots, settings });
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

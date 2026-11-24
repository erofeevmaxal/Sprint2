using System;
using System.Linq;
using System.Reflection;
using Sprint2.Presentation.Robots;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Math = System.Math;
using SphereCollider = UnityEngine.SphereCollider;

public static class RobotSizeChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game" }))
            CheckRoot(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)));

        int views = 0, bodies = 0;
        foreach (var name in new[] { "Main", "Simulation" })
        {
            var path = "Assets/Game/Scenes/" + name + ".unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                foreach (var root in roots) CheckRoot(root);
                views += roots.Sum(root => root.GetComponentsInChildren<RobotEntityView>(true).Length);
                bodies += roots.Sum(root => root.GetComponentsInChildren<RobotBodyAuthoring>(true).Length);
                if (name == "Simulation") CheckBaking(roots);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
        Check(views == 4 && bodies == 4, "Initial robot count changed.");
        Check(Math.Abs(ArenaNavigationSettings.Create().agentRadius - 1.3f) < 0.00001f, "Navigation radius did not double.");
        return "PASS: initial and round-prefab robot visuals are 1.2 (formerly 0.6); all authored and four baked collider radii are 1.1 (formerly 0.55); navigation radius is 1.3.";
    }

    private static void CheckRoot(GameObject root)
    {
        foreach (var view in root.GetComponentsInChildren<RobotIdleView>(true))
            Check(Math.Abs(view.transform.localScale.x - 1.2f) < 0.00001f &&
                Math.Abs(view.transform.localScale.y - 1.2f) < 0.00001f, "Wrong robot sprite size: " + root.name);
        foreach (var body in root.GetComponentsInChildren<RobotBodyAuthoring>(true))
            Check(Math.Abs(body.GetComponent<SphereCollider>().radius - 1.1f) < 0.00001f,
                "Wrong authored robot collider size: " + root.name);
    }

    private static void CheckBaking(GameObject[] roots)
    {
        using var store = new BlobAssetStore(128);
        using var world = new World("Robot size baking", WorldFlags.Conversion);
        var assembly = typeof(Baker<>).Assembly;
        var settingsType = assembly.GetType("Unity.Entities.BakingSettings", true);
        var settings = Activator.CreateInstance(settingsType);
        settingsType.GetProperty("BlobAssetStore").SetValue(settings, store);
        assembly.GetType("Unity.Entities.BakingUtility", true).GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { world, roots, settings });
        using var robots = world.EntityManager.CreateEntityQuery(typeof(RobotIdentity), typeof(PhysicsCollider));
        using var colliders = robots.ToComponentDataArray<PhysicsCollider>(Allocator.Temp);
        Check(colliders.Length == 4, "Not all robot colliders baked.");
        foreach (var collider in colliders)
            Check(math.all(math.abs(collider.Value.Value.CalculateAabb().Extents - 2.2f) < 0.0001f),
                "Baked robot collision geometry did not double.");
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }
}

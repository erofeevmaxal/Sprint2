using System;
using System.Linq;
using Sprint2.Arena.Spawning;
using Sprint2.Editor;
using Sprint2.Presentation.Robots;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MoveArenaToSpawnScene
{
    private const string ArenaPrefab = "Assets/Game/Arena/Assets/Arena.prefab";
    private const string PhysicsPrefab = "Assets/Game/Arena/Assets/Collision/ArenaPhysics.prefab";

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        var main = SceneManager.GetSceneByPath(WindowsBuild.ScenePath);
        var destination = ArenaPreviewSetup.OpenArenaScene();
        var simulation = SceneManager.GetSceneByPath(SimulationSceneSetup.ScenePath);
        bool simulationWasLoaded = simulation.IsValid() && simulation.isLoaded;
        if (!simulationWasLoaded)
            simulation = EditorSceneManager.OpenScene(SimulationSceneSetup.ScenePath, OpenSceneMode.Additive);

        try
        {
            var views = main.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<RobotEntityView>()).ToArray();
            var poses = views.Select(view => view.transform.localToWorldMatrix).ToArray();
            var bodies = simulation.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<RobotBodyAuthoring>()).ToArray();
            var executors = simulation.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ProgramExecutorAuthoring>()).ToArray();

            MovePrefab(main, destination, ArenaPrefab);
            MovePrefab(simulation, destination, PhysicsPrefab);

            for (int i = 0; i < views.Length; i++)
                Check(views[i].gameObject.scene == main && views[i].transform.localToWorldMatrix == poses[i], "Robot view moved.");
            Check(bodies.Length == 4 && bodies.All(body => body.gameObject.scene == simulation), "Robot bodies moved.");
            Check(executors.Length == 4 && executors.All(executor => executor.gameObject.scene == simulation), "Program executors moved.");
            Check(destination.GetRootGameObjects().All(root =>
                root.GetComponentsInChildren<RobotEntityView>().Length == 0
                && root.GetComponentsInChildren<RobotBodyAuthoring>().Length == 0), "Arena scene contains robots.");
            Check(destination.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>()).Count() == 7,
                "Spawn points were lost.");

            EditorSceneManager.SaveScene(main);
            EditorSceneManager.SaveScene(simulation);
            EditorSceneManager.SaveScene(destination);
            SceneManager.SetActiveScene(destination);
            SceneView.RepaintAll();
            return "Moved only Arena and ArenaPhysics prefab instances into WorldObjects, preserving transforms and prefab links. Seven spawn points remain there; four robot views remain unchanged in Main, and four bodies plus executors remain in Simulation. Saved all three scenes without entering Play Mode.";
        }
        finally
        {
            if (!simulationWasLoaded) EditorSceneManager.CloseScene(simulation, true);
        }
    }

    private static void MovePrefab(Scene source, Scene destination, string path)
    {
        var existing = destination.GetRootGameObjects().SingleOrDefault(root => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) == path);
        if (existing != null) return;
        var instance = source.GetRootGameObjects().Single(root => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) == path);
        var pose = instance.transform.localToWorldMatrix;
        SceneManager.MoveGameObjectToScene(instance, destination);
        Check(instance.transform.localToWorldMatrix == pose && PrefabUtility.IsPartOfPrefabInstance(instance), "Arena transform or prefab link changed.");
        EditorSceneManager.MarkSceneDirty(source);
        EditorSceneManager.MarkSceneDirty(destination);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

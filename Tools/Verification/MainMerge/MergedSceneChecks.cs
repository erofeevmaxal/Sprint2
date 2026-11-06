using System;
using System.Linq;
using System.Reflection;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Match;
using Sprint2.Presentation.Arena;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
using Unity.Scenes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class MergedSceneChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        var main = SceneManager.GetSceneByPath("Assets/Game/Scenes/Main.unity");
        Check(main.IsValid() && main.isLoaded, "Main must be loaded.");
        var roots = main.GetRootGameObjects();
        var presentation = roots.SelectMany(root => root.GetComponentsInChildren<ArenaCellsView>(true)).Single();
        Check(PrefabUtility.IsPartOfPrefabInstance(presentation), "Territory presentation must be a saved prefab in Main.");
        var subScenes = roots.SelectMany(root => root.GetComponentsInChildren<SubScene>()).ToArray();
        Check(subScenes.Length == 2 && subScenes.All(scene => scene.AutoLoadScene), "Main must auto-load both subscenes.");

        var simulation = Open("Assets/Game/Scenes/Simulation.unity", out bool closeSimulation);
        var objects = Open("Assets/Game/Scenes/WorldObjects.unity", out bool closeObjects);
        try
        {
            var allRoots = simulation.GetRootGameObjects().Concat(objects.GetRootGameObjects()).ToArray();
            Check(!allRoots.Any(root => root.GetComponentInChildren<ArenaCellsView>(true) != null), "Presentation cannot live inside a baking SubScene.");
            Check(objects.GetRootGameObjects().Count(root => root.name == "Arena") == 1, "WorldObjects must own one arena.");
            Check(!simulation.GetRootGameObjects().Any(root => root.name == "Arena" || root.name == "ArenaPhysics"), "Old arena physics is duplicated.");
            using var store = new BlobAssetStore(128);
            using var world = new World("Merged scenes — isolated Edit Mode", WorldFlags.Conversion);
            var assembly = typeof(Baker<>).Assembly;
            var settingsType = assembly.GetType("Unity.Entities.BakingSettings", true);
            var settings = Activator.CreateInstance(settingsType);
            settingsType.GetProperty("BlobAssetStore").SetValue(settings, store);
            assembly.GetType("Unity.Entities.BakingUtility", true)
                .GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { world, allRoots, settings });
            var manager = world.EntityManager;
            using var cells = manager.CreateEntityQuery(typeof(ArenaCell), typeof(CellOwner));
            using var match = manager.CreateEntityQuery(typeof(MatchState), typeof(RoundClock), typeof(RoundResult), typeof(ScoredCell));
            using var bodies = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(PhysicsCollider));
            using var executors = manager.CreateEntityQuery(typeof(ProgramExecutor));
            using var points = manager.CreateEntityQuery(typeof(SpawnPoint));
            Check(cells.CalculateEntityCount() == presentation.Cells.Length && cells.CalculateEntityCount() == 1341, "Merged field lost cell data.");
            Check(match.CalculateEntityCount() == 1 && match.GetSingleton<RoundClock>().Duration == 120, "Merged match lost timer or score components.");
            Check(bodies.CalculateEntityCount() == 4 && executors.CalculateEntityCount() == 4 && points.CalculateEntityCount() == 31, "Merged scene lost robots, executors or spawn points.");
            CheckPresentation(world, cells, match);
            return "PASS: combined baking preserves 1341 cells, four robots, four executors, 31 spawn points and 120-second round. Main presentation reads real ECS ownership into vertex colors; score snapshot and neutral reset both reach the mesh. No game or physics loop was started.";
        }
        finally
        {
            if (closeSimulation) EditorSceneManager.CloseScene(simulation, true);
            if (closeObjects) EditorSceneManager.CloseScene(objects, true);
        }
    }

    private static void CheckPresentation(World world, EntityQuery cells, EntityQuery match)
    {
        var preview = EditorSceneManager.NewPreviewScene();
        var previousWorld = World.DefaultGameObjectInjectionWorld;
        GameObject root = null;
        Mesh mesh = null;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        try
        {
            root = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(Sprint2.Editor.TerritoryViewAssets.ViewPath), preview);
            var view = root.GetComponent<ArenaCellsView>();
            // Invoke only the presentation bridge in Edit Mode, never an update loop.
            typeof(ArenaCellsView).GetMethod("Awake", flags).Invoke(view, null);
            mesh = (Mesh)typeof(ArenaCellsView).GetField("mesh", flags).GetValue(view);
            World.DefaultGameObjectInjectionWorld = world;
            using var entities = cells.ToEntityArray(Allocator.Temp);
            var manager = world.EntityManager;
            manager.SetComponentData(entities[0], new CellOwner { Value = TerritoryOwner.Blue });
            manager.SetComponentData(entities[1], new CellOwner { Value = TerritoryOwner.Blue });
            manager.SetComponentData(entities[2], new CellOwner { Value = TerritoryOwner.Red });
            typeof(ArenaCellsView).GetMethod("LateUpdate", flags).Invoke(view, null);
            var vertexColors = mesh.colors32;
            for (int i = 0; i < 3; i++)
            {
                var coordinate = manager.GetComponentData<ArenaCell>(entities[i]).Coordinate;
                var visual = view.Cells.Single(cell => cell.Coordinate.x == coordinate.x && cell.Coordinate.y == coordinate.y);
                Color32 expected = TerritoryPalette.Color(i < 2 ? TerritoryOwner.Blue : TerritoryOwner.Red);
                Check(vertexColors[visual.FirstVertex].Equals(expected), "ECS ownership did not reach the presentation mesh.");
            }
            var state = match.GetSingleton<MatchState>();
            state.Finished = true;
            manager.SetComponentData(match.GetSingletonEntity(), state);
            world.GetOrCreateSystemManaged<RoundScoreSystem>().Update();
            var result = match.GetSingleton<RoundResult>();
            Check(result.BlueCells == 2 && result.RedCells == 1, "Merged scoring lost final ownership.");
            typeof(ArenaCellsView).GetMethod("LateUpdate", flags).Invoke(view, null);
            Check(mesh.colors32.All(color => color.a == 0), "Paint reset did not reach the presentation mesh.");
        }
        finally
        {
            if (root != null)
            {
                var view = root.GetComponent<ArenaCellsView>();
                typeof(ArenaCellsView).GetMethod("Disconnect", flags).Invoke(view, null);
                // Runtime uses Destroy; this isolated Edit Mode check owns the mesh itself.
                typeof(ArenaCellsView).GetField("mesh", flags).SetValue(view, null);
            }
            World.DefaultGameObjectInjectionWorld = previousWorld;
            EditorSceneManager.ClosePreviewScene(preview);
            if (mesh != null) Object.DestroyImmediate(mesh);
        }
    }

    private static Scene Open(string path, out bool opened)
    {
        var scene = SceneManager.GetSceneByPath(path);
        opened = !scene.IsValid() || !scene.isLoaded;
        return opened ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : scene;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

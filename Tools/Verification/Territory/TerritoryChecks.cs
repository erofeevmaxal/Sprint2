using System;
using System.Linq;
using System.Reflection;
using Sprint2.Arena.Cells;
using Sprint2.Composition;
using Sprint2.Match;
using Sprint2.Presentation.Arena;
using Sprint2.Presentation.Results;
using Sprint2.Robots;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TerritoryChecks
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    public static string[] Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        ClockAndScore();
        SavedAssets();
        BakeCells();
        return new[]
        {
            "120-second clock waits for readiness, runs exactly 7200 fixed ticks, stops bodies and never restarts from retained readiness.",
            "Final ownership counts once; repainting transfers the point, neutral cells do not score; snapshot survives clearing the field.",
            "Saved cells match clipped mesh coordinates; results tile capacity and all UI references are valid.",
            "Saved Simulation bakes into one entity per cell plus a configured round clock/result buffer. No Play Mode or physics simulation."
        };
    }

    private static void ClockAndScore()
    {
        using var world = new World("Territory checks — isolated Edit Mode");
        var manager = world.EntityManager;
        var match = manager.CreateEntity(typeof(MatchState), typeof(RoundClock), typeof(RoundResult));
        manager.AddBuffer<ScoredCell>(match);
        manager.SetComponentData(match, new MatchState { PlayerOneReady = true, PlayerTwoReady = true });
        manager.SetComponentData(match, new RoundClock { Duration = 120, Remaining = 120 });
        var robot = manager.CreateEntity(typeof(RobotIdentity), typeof(PhysicsVelocity));
        manager.SetComponentData(robot, new PhysicsVelocity { Linear = new float3(1, 0, 0) });
        var blue = Cell(manager, new int2(-1, 0), TerritoryOwner.Blue);
        var red = Cell(manager, new int2(0, 0), TerritoryOwner.Blue);
        manager.SetComponentData(red, new CellOwner { Value = TerritoryOwner.Red });
        Cell(manager, new int2(1, 0), TerritoryOwner.Neutral);
        var clock = world.GetOrCreateSystemManaged<RoundClockSystem>();
        var score = world.GetOrCreateSystemManaged<RoundScoreSystem>();
        var readiness = world.GetOrCreateSystemManaged<MatchReadinessSystem>();
        world.SetTime(new TimeData(0, 1f / 60));
        clock.Update();
        Check(manager.GetComponentData<RoundClock>(match).Remaining == 120, "Clock consumed preparation time.");
        readiness.Update();
        Check(manager.GetComponentData<MatchState>(match).Running, "Ready round did not start.");

        for (int tick = 1; tick <= 7200; tick++)
        {
            world.SetTime(new TimeData(tick / 60.0, 1f / 60));
            clock.Update();
            if (tick < 7200) Check(manager.GetComponentData<MatchState>(match).Running, "Round ended early.");
        }
        var state = manager.GetComponentData<MatchState>(match);
        Check(state.Finished && !state.Running, "Round did not finish at 120 seconds.");
        Check(manager.GetComponentData<PhysicsVelocity>(robot).Linear.Equals(float3.zero), "Body velocity remains after round.");
        score.Update();
        var result = manager.GetComponentData<RoundResult>(match);
        Check(result.Counted && result.BlueCells == 1 && result.RedCells == 1, "Final ownership score is wrong.");
        Check(manager.GetBuffer<ScoredCell>(match).Length == 2, "Snapshot includes neutral cells or loses painted cells.");
        Check(manager.GetComponentData<CellOwner>(blue).Value == TerritoryOwner.Neutral
            && manager.GetComponentData<CellOwner>(red).Value == TerritoryOwner.Neutral, "Round paint was not cleared.");
        readiness.Update();
        score.Update();
        Check(!manager.GetComponentData<MatchState>(match).Running, "Finished round restarted from old readiness.");
        Check(manager.GetComponentData<RoundResult>(match).BlueCells == 1
            && manager.GetBuffer<ScoredCell>(match).Length == 2, "Repeated scoring overwrote the final snapshot.");

        manager.SetComponentData(match, new RoundResult());
        score.Update();
        result = manager.GetComponentData<RoundResult>(match);
        Check(result.Counted && result.BlueCells == 0 && result.RedCells == 0, "Empty field did not produce 0:0.");
    }

    private static Entity Cell(EntityManager manager, int2 coordinate, TerritoryOwner owner)
    {
        var entity = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
        manager.SetComponentData(entity, new ArenaCell { Coordinate = coordinate });
        manager.SetComponentData(entity, new CellOwner { Value = owner });
        return entity;
    }

    private static void SavedAssets()
    {
        var cells = AssetDatabase.LoadAssetAtPath<GameObject>(Sprint2.Editor.TerritorySceneSetup.CellsPath)
            .GetComponentsInChildren<ArenaCellAuthoring>();
        var view = AssetDatabase.LoadAssetAtPath<GameObject>(Sprint2.Editor.TerritoryViewAssets.ViewPath)
            .GetComponent<ArenaCellsView>();
        Check(cells.Length > 1000 && cells.Length == view.Cells.Length, "Cell data and visuals disagree.");
        Check(cells.Select(cell => cell.Coordinate).Distinct().Count() == cells.Length, "Duplicate cell coordinate.");
        Check(cells.All(cell => cell.InitialOwner == TerritoryOwner.Neutral), "Saved field is not neutral.");
        var coordinates = cells.Select(cell => cell.Coordinate).ToHashSet();
        Check(view.Cells.All(cell => coordinates.Contains(cell.Coordinate)), "Mesh references a missing cell.");
        var vertices = view.GetComponent<MeshFilter>().sharedMesh.vertices;
        foreach (var cell in view.Cells)
        for (int i = cell.FirstVertex; i < cell.FirstVertex + cell.VertexCount; i++)
            Check(vertices[i].x >= cell.Coordinate.x - 0.001f && vertices[i].x <= cell.Coordinate.x + 1.001f
                && vertices[i].y >= cell.Coordinate.y - 0.001f && vertices[i].y <= cell.Coordinate.y + 1.001f,
                "Paint geometry crosses a grid line.");

        var shell = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        var results = shell.GetComponentInChildren<RoundResultsView>(true);
        Check(results != null && results.Tiles.Length == cells.Length && results.Tiles.All(tile => tile != null), "Results pool cannot display the full field.");
        Check(results.ArenaImage != null && results.PileArea != null && results.SkipButton != null
            && !results.Panel.activeSelf, "Results links or initial visibility are invalid.");
        Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Match/Prefabs/MatchState.prefab")
            .GetComponent<MatchAuthoring>().RoundDurationSeconds == 120, "Saved duration is not 120 seconds.");
        Check(CellCoordinates.FromPosition(new float2(-0.1f, 0.1f)).Equals(new int2(-1, 0)), "Negative coordinate mapping is wrong.");

        using var world = new World("Territory composition check");
        SimulationComposition.Install(world);
        var order = world.GetExistingSystemManaged<RobotSimulationGroup>().ManagedSystems
            .Where(system => system is MatchReadinessSystem or RobotActionsGroup or RoundClockSystem or RoundScoreSystem)
            .ToArray();
        Check(order.Length == 4 && order[0] is MatchReadinessSystem && order[1] is RobotActionsGroup
            && order[2] is RoundClockSystem && order[3] is RoundScoreSystem, "Round systems run in the wrong order.");
    }

    private static void BakeCells()
    {
        const string path = "Assets/Game/Scenes/Simulation.unity";
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            using var store = new BlobAssetStore(128);
            using var world = new World("Territory baking check", WorldFlags.Conversion);
            var assembly = typeof(Baker<>).Assembly;
            var settingsType = assembly.GetType("Unity.Entities.BakingSettings", true);
            var settings = Activator.CreateInstance(settingsType);
            settingsType.GetProperty("BlobAssetStore").SetValue(settings, store);
            assembly.GetType("Unity.Entities.BakingUtility", true)
                .GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { world, scene.GetRootGameObjects(), settings });
            var manager = world.EntityManager;
            using var cells = manager.CreateEntityQuery(typeof(ArenaCell), typeof(CellOwner));
            using var match = manager.CreateEntityQuery(typeof(MatchState), typeof(RoundClock), typeof(RoundResult), typeof(ScoredCell));
            int expected = AssetDatabase.LoadAssetAtPath<GameObject>(Sprint2.Editor.TerritorySceneSetup.CellsPath)
                .GetComponentsInChildren<ArenaCellAuthoring>().Length;
            Check(cells.CalculateEntityCount() == expected, "Baking lost cell entities.");
            Check(match.CalculateEntityCount() == 1 && match.GetSingleton<RoundClock>().Remaining == 120, "Baking lost round settings.");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}

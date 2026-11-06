using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Equipment;
using Sprint2.Presentation.Equipment;
using Sprint2.Presentation.Paint;
using Sprint2.Presentation.Robots;
using Sprint2.Programming;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Selection;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class EquipmentChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        var main = Open("Assets/Game/Scenes/Main.unity", out bool closeMain);
        try
        {
            var roots = main.GetRootGameObjects();
            var views = roots.SelectMany(root => root.GetComponentsInChildren<RobotEquipmentView>(true)).ToArray();
            Check(views.Length == 4 && views.All(view => view.Painter != null && !view.Module.enabled),
                "Saved robots are missing equipment displays.");
            var badge = roots.SelectMany(root => root.GetComponentsInChildren<RobotPaintHover>(true)).Single();
            Check(!badge.Badge.gameObject.activeSelf && !badge.Label.raycastTarget, "Paint badge intercepts the pointer.");
            var toolbox = roots.SelectMany(root => root.GetComponentsInChildren<ProgrammingToolboxPanel>(true)).Single();
            Check(toolbox.Toggle.GetComponent<CanvasGroup>().ignoreParentGroups, "Toolbox button is locked with the editor.");
        }
        finally { if (closeMain) EditorSceneManager.CloseScene(main, true); }

        var arena = Open("Assets/Game/Scenes/WorldObjects.unity", out bool closeArena);
        var simulation = Open("Assets/Game/Scenes/Simulation.unity", out bool closeSimulation);
        try
        {
            var arenaRoots = arena.GetRootGameObjects();
            var points = arenaRoots.SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>()).ToArray();
            var modules = points.Where(point => point.Type == WorldObjectType.Module).ToArray();
            Check(modules.Length == 18 && modules.All(point => point.Probability == 1 && point.Pool.Prefabs.Length == 4),
                "There must be 18 guaranteed module spawn points with four choices.");
            Check(points.Select(point => point.ObjectId).Distinct().Count() == points.Length, "Duplicate object IDs.");
            var navigation = arenaRoots.Select(root => root.GetComponent<ArenaNavigationAuthoring>()).Single(value => value != null);
            var navMesh = NavMesh.AddNavMeshData(navigation.Data);
            try
            {
                var route = new List<Vector3>();
                foreach (var point in modules)
                    Check(SmoothNavigationPath.Build(new Vector3(-15, 0, 0), point.transform.position, 0.15f, route) &&
                        SmoothNavigationPath.Build(new Vector3(15, 0, 0), point.transform.position, 0.15f, route),
                        $"Module spawn {point.name} is unreachable.");
                CheckBakedWorld(arenaRoots.Concat(simulation.GetRootGameObjects()).ToArray());
            }
            finally { navMesh.Remove(); }
        }
        finally
        {
            if (closeArena) EditorSceneManager.CloseScene(arena, true);
            if (closeSimulation) EditorSceneManager.CloseScene(simulation, true);
        }

        return "PASS: saved prefabs and UI, 18 unique spawns, both base connections, compiled paint command, pickup, pop and local paint consumption. No Play Mode.";
    }

    private static void CheckBakedWorld(GameObject[] roots)
    {
        using var store = new BlobAssetStore(128);
        using var world = new World("Equipment Edit Mode", WorldFlags.Conversion);
        var assembly = typeof(Baker<>).Assembly;
        var settings = Activator.CreateInstance(assembly.GetType("Unity.Entities.BakingSettings", true));
        settings.GetType().GetProperty("BlobAssetStore").SetValue(settings, store);
        assembly.GetType("Unity.Entities.BakingUtility", true)
            .GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { world, roots, settings });

        var manager = world.EntityManager;
        var spawn = world.GetOrCreateSystemManaged<InitialWorldSpawnSystem>();
        spawn.Update();
        world.GetOrCreateSystemManaged<PermanentZoneColorSystem>().Update();
        using var pickups = manager.CreateEntityQuery(typeof(ModulePickup), typeof(LocalTransform));
        using var moduleEntities = pickups.ToEntityArray(Allocator.Temp);
        Check(moduleEntities.Length == 18, "At least one module failed to spawn.");
        spawn.Update();
        Check(pickups.CalculateEntityCount() == 18, "Initialization duplicated modules.");
        foreach (var entity in moduleEntities)
            Check(manager.HasComponent<SpriteRenderer>(entity) && !manager.HasComponent<PhysicsCollider>(entity),
                "A pickup lacks a baked sprite or blocks robot movement.");

        using var robots = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(RobotPaint), typeof(RobotEquipment));
        using var bodies = robots.ToEntityArray(Allocator.Temp);
        using var sources = manager.CreateEntityQuery(typeof(PaintSource));
        using var supplies = sources.ToEntityArray(Allocator.Temp);
        Check(bodies.Length == 4 && supplies.Length == 2, "Baking lost paint reserves.");
        foreach (var source in supplies)
        {
            var stock = manager.GetComponentData<PaintSource>(source);
            Check(stock.Amount == stock.Capacity / 2, "Base is not half full.");
        }

        var programXml = "<xml><block type='unit_state' id='start'><field name='NAME'>Старт</field>"
            + "<field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field>"
            + "<next><block type='unit_take_paint' id='take'/></next></block></xml>";
        Check(BlockProgramCompiler.TryCompile(programXml, out var program, out _), "Paint block does not compile.");
        using var executors = manager.CreateEntityQuery(typeof(ProgramExecutor));
        using var executorEntities = executors.ToEntityArray(Allocator.Temp);

        foreach (var robot in bodies)
        {
            var position = manager.GetComponentData<LocalTransform>(robot).Position;
            Check(!RobotPaintTransfer.Take(manager, robot), "Paint was taken from outside the own-color path.");
            var color = manager.GetComponentData<ColorAffiliation>(robot).Color;
            var source = supplies.First(entity => manager.GetComponentData<ColorAffiliation>(entity).Color == color);
            float x = color == AffiliationColor.Blue ? -19.5f : 20.1f;
            var target = new Vector3(x, math.sign(position.y) * 1.9f, 0);
            manager.SetComponentData(robot, LocalTransform.FromPosition(target));

            var executor = executorEntities.First(entity => manager.GetComponentData<ProgramExecutor>(entity).Robot == robot);
            var execution = manager.GetComponentObject<ProgramExecution>(executor);
            execution.SetProgram(program);
            float initial = manager.GetComponentData<PaintSource>(source).Amount;
            world.GetOrCreateSystemManaged<ProgramExecutorSystem>().Update();
            var tank = manager.GetComponentData<RobotPaint>(robot);
            Check(execution.LastActionSucceeded && tank.Amount == tank.Capacity, "Paint command did not fill the robot.");
            Check(manager.GetComponentData<PaintSource>(source).Amount == initial - tank.Amount,
                "Transfer did not debit the base.");
            Check(!RobotPaintTransfer.Take(manager, robot), "A full tank accepted more paint.");
            execution.SetProgram(null);
            manager.SetComponentData(robot, LocalTransform.FromPosition(position));
        }

        var collector = bodies[0];
        var pickup = moduleEntities[0];
        var pose = manager.GetComponentData<LocalTransform>(pickup);
        var item = manager.GetComponentData<ModulePickup>(pickup);
        item.Kind = ModuleKind.Painter;
        manager.SetComponentData(pickup, item);
        manager.SetComponentData(collector, LocalTransform.FromPosition(pose.Position));
        var contender = bodies[1];
        manager.SetComponentData(contender, LocalTransform.FromPosition(pose.Position + new float3(0.4f, 0, 0)));
        world.SetTime(new TimeData(1, 1f / 60));
        world.GetOrCreateSystemManaged<ModulePickupSystem>().Update();
        Check(manager.GetComponentData<RobotEquipment>(collector).Kind == ModuleKind.Painter &&
            manager.GetComponentData<RobotEquipment>(contender).Kind == ModuleKind.None, "Pickup did not choose the closest robot once.");
        Check(manager.GetComponentData<ModulePickup>(pickup).Collected &&
            manager.GetComponentData<ObjectReferenceId>(pickup).Value == 0, "Consumed pickup remains selectable.");

        var renderer = manager.GetComponentObject<SpriteRenderer>(pickup);
        var visual = world.GetOrCreateSystemManaged<ModulePickupVisualSystem>();
        float width = renderer.size.x;
        world.SetTime(new TimeData(1.12, 0.12f));
        visual.Update();
        Check(renderer.size.x > width && renderer.color.a < 1 && renderer.enabled, "Pop or fade did not start.");
        world.SetTime(new TimeData(1.35, 0.23f));
        visual.Update();
        Check(!renderer.enabled, "Collected pickup did not disappear.");

        using var cells = manager.CreateEntityQuery(typeof(ArenaCell), typeof(CellOwner));
        using var cellEntities = cells.ToEntityArray(Allocator.Temp);
        var coordinate = CellCoordinates.FromPosition(pose.Position.xy);
        var cell = cellEntities.First(entity => manager.GetComponentData<ArenaCell>(entity).Coordinate.Equals(coordinate));
        var paint = world.GetOrCreateSystemManaged<RobotPainterSystem>();
        var before = manager.GetComponentData<RobotPaint>(collector).Amount;
        world.SetTime(new TimeData(1.36, 1f / 60));
        paint.Update();
        var owner = manager.GetComponentData<ColorAffiliation>(collector).Color == AffiliationColor.Blue
            ? TerritoryOwner.Blue : TerritoryOwner.Red;
        Check(manager.GetComponentData<CellOwner>(cell).Value == owner &&
            manager.GetComponentData<RobotPaint>(collector).Amount == before - 1, "Painter did not paint and debit its own tank.");
        paint.Update();
        Check(manager.GetComponentData<RobotPaint>(collector).Amount == before - 1, "Revisiting own paint charged the robot.");
    }

    private static Scene Open(string path, out bool close)
    {
        var scene = SceneManager.GetSceneByPath(path);
        close = !scene.IsValid() || !scene.isLoaded;
        return close ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : scene;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

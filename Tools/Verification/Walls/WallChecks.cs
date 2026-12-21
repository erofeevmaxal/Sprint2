using Sprint2.Balance;
using System;
using System.Linq;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Selection;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Rendering;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;

public static class WallChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        var roots = scene.GetRootGameObjects();
        var authoring = roots.SelectMany(root => root.GetComponentsInChildren<WallAuthoring>()).ToArray();
        Check(authoring.Length == 15, "Expected six active arena walls and nine new shapes, got " + authoring.Length);
        Check(authoring.All(wall => BalanceConfig.Read<WallBalance>(wall.Config).Physics.Mass > 1 && wall.Color == AffiliationColor.Neutral), "Walls must start heavy and neutral: "
            + string.Join(", ", authoring.Select(wall => wall.name + " mass=" + BalanceConfig.Read<WallBalance>(wall.Config).Physics.Mass + " color=" + wall.Color)));
        Check(authoring.Select(wall => wall.ObjectId).Distinct().Count() == authoring.Length, "Wall IDs must be unique.");
        Check(authoring.All(wall => PrefabUtility.IsPartOfPrefabInstance(wall)), "Every wall must be a prefab instance.");

        foreach (string shape in new[] { "Circle", "Square", "Triangle" })
            Check(authoring.Count(wall => wall.name.StartsWith(shape + "Wall")) == 3, "Expected three " + shape + " walls.");

        using var store = new BlobAssetStore(128);
        using var world = new World("Walls Edit Mode verification", WorldFlags.Conversion);
        var assembly = typeof(Baker<>).Assembly;
        var settings = Activator.CreateInstance(assembly.GetType("Unity.Entities.BakingSettings", true));
        settings.GetType().GetProperty("BlobAssetStore").SetValue(settings, store);
        assembly.GetType("Unity.Entities.BakingUtility", true).GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { world, roots, settings });
        var manager = world.EntityManager;
        using var walls = manager.CreateEntityQuery(typeof(Wall));
        using var entities = walls.ToEntityArray(Allocator.Temp);
        Check(entities.Length == authoring.Length, "Baked wall count differs from scene.");
        foreach (var entity in entities)
        {
            Check(manager.GetComponentData<WorldObject>(entity).Type == WorldObjectType.Wall, "Incorrect object category.");
            Check(manager.HasComponent<MaterialMeshInfo>(entity) && manager.HasComponent<PhysicsCollider>(entity), "Rendering and physics must share the wall entity.");
            Check(manager.HasComponent<PhysicsVelocity>(entity) && manager.HasComponent<PhysicsWorldIndex>(entity), "Wall lacks dynamic physics.");
            Check(!manager.HasComponent<Parent>(entity), "Wall must have a world-space physical pose.");
            int id = manager.GetComponentData<ObjectReferenceId>(entity).Value;
            float mass = authoring.Single(wall => wall.ObjectId == id).Mass;
            Check(math.abs(manager.GetComponentData<PhysicsMass>(entity).InverseMass - 1 / mass) < 0.00001f, "Wall mass differs from authoring.");
            Check(manager.GetComponentData<PhysicsMass>(entity).InverseInertia.z > 0, "Wall cannot rotate in the field plane.");
            Check(manager.GetComponentData<ColorAffiliation>(entity).Color == AffiliationColor.Neutral, "Wall did not bake neutral.");
            Check(manager.GetBuffer<ArenaWallTriangle>(entity).Length > 0, "Wall footprint is empty.");
        }

        // Add only temporary verification cells, outside any game/physics loop.
        for (int y = -14; y < 14; y++)
        for (int x = -23; x < 23; x++)
        {
            var cell = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
            manager.SetComponentData(cell, new ArenaCell { Coordinate = new int2(x, y) });
        }
        world.GetOrCreateSystemManaged<ArenaCellOccupancySystem>().Update();
        var painter = entities.First(entity => manager.GetName(entity) == "CircleWall1");
        var paint = world.GetOrCreateSystemManaged<WallPaintSystem>();
        paint.Update();
        Check(Count(manager, TerritoryOwner.Blue) == 0 && Count(manager, TerritoryOwner.Red) == 0, "Neutral walls painted cells.");
        manager.SetComponentData(painter, new ColorAffiliation { Color = AffiliationColor.Blue });
        paint.Update();
        int firstBlue = Count(manager, TerritoryOwner.Blue);
        Check(firstBlue == 0, "Changing ownership repainted a stationary wall.");
        var pose = manager.GetComponentData<LocalTransform>(painter);
        pose.Position.x += 4;
        pose.Rotation = quaternion.RotateZ(0.4f);
        manager.SetComponentData(painter, pose);
        world.GetOrCreateSystemManaged<WallGeometrySystem>().Update();
        paint.Update();
        Check(Count(manager, TerritoryOwner.Blue) >= 4, "Moving wall did not paint its footprint.");
        manager.SetComponentData(painter, new ColorAffiliation { Color = AffiliationColor.Red });
        paint.Update();
        Check(Count(manager, TerritoryOwner.Red) == 0, "Stopped wall erased enemy ground after an owner change.");
        pose.Position.x += 4;
        manager.SetComponentData(painter, pose);
        world.GetOrCreateSystemManaged<WallGeometrySystem>().Update();
        paint.Update();
        Check(Count(manager, TerritoryOwner.Red) >= 4 && Count(manager, TerritoryOwner.Blue) > 0, "Recolored wall did not paint its new color or erased the old trail.");
        var triangleWall = entities.First(entity => manager.GetName(entity) == "TriangleWall1");
        pose = manager.GetComponentData<LocalTransform>(triangleWall);
        pose.Position = new float3(0, 5, 0.1f);
        pose.Rotation = quaternion.RotateZ(math.PI * 0.5f);
        manager.SetComponentData(triangleWall, pose);
        world.GetOrCreateSystemManaged<WallGeometrySystem>().Update();
        var local = manager.GetBuffer<WallShapeTriangle>(triangleWall)[0];
        var global = manager.GetBuffer<ArenaWallTriangle>(triangleWall)[0];
        Check(math.distance(global.B, math.transform(pose.ToMatrix(), new float3(local.B, 0)).xy) < 0.001f,
            "Footprint did not follow wall translation and rotation.");
        CheckNavigation(manager, world, painter);
        CheckSelection(world, painter);
        return "PASS: 15 active prefab walls; three circles/squares/triangles; unique IDs; configured dynamic masses; XY rotation; unified rendering/collision; neutral initial colors; removed painters; full-footprint painting without supply; persistent trail after movement/recoloring; transformed geometry. Isolated Edit Mode worlds only; no game or physics loop was started.";
    }

    private static void CheckNavigation(EntityManager manager, World world, Entity wall)
    {
        var sourceType = typeof(Sprint2.Robots.Navigation.ArenaNavigation).Assembly.GetType("Sprint2.Robots.Navigation.ArenaNavigationSources");
        var sources = Activator.CreateInstance(sourceType, true);
        var rebuild = sourceType.GetMethod("Rebuild", BindingFlags.Instance | BindingFlags.NonPublic);
        var data = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/Game/Robots/Navigation/Assets/ArenaNavigation.asset"));
        var floor = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Robots/Navigation/Assets/ArenaFloor.asset");
        var offset = new Vector3(200, 0, 0);
        var instance = NavMesh.AddNavMeshData(data, offset, Quaternion.identity);
        try
        {
            rebuild.Invoke(sources, new object[] { manager, data, floor });
            var pose = manager.GetComponentData<LocalTransform>(wall);
            var previous = new Vector3(pose.Position.x, 0, pose.Position.y) + offset;
            Check(!NavMesh.SamplePosition(previous, out _, 0.1f, NavMesh.AllAreas), "Navigation does not block the current wall footprint.");
            pose.Position.x += 4;
            manager.SetComponentData(wall, pose);
            world.GetOrCreateSystemManaged<WallGeometrySystem>().Update();
            rebuild.Invoke(sources, new object[] { manager, data, floor });
            Check(NavMesh.SamplePosition(previous, out _, 0.1f, NavMesh.AllAreas), "Navigation did not release the wall's previous position.");
            Check(!NavMesh.SamplePosition(new Vector3(pose.Position.x, 0, pose.Position.y) + offset, out _, 0.1f, NavMesh.AllAreas),
                "Navigation did not follow the moved wall.");
        }
        finally
        {
            instance.Remove();
            ((IDisposable)sources).Dispose();
            UnityEngine.Object.DestroyImmediate(data);
        }
    }

    private static void CheckSelection(World world, Entity wall)
    {
        var old = World.DefaultGameObjectInjectionWorld;
        try
        {
            World.DefaultGameObjectInjectionWorld = world;
            var type = typeof(Sprint2.Programming.Compilation.BlockProgramCompiler).Assembly.GetType("Sprint2.Programming.MapObjectTargets");
            var targets = Activator.CreateInstance(type, true);
            type.GetMethod("Refresh", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(targets, null);
            var pose = world.EntityManager.GetComponentData<LocalTransform>(wall);
            int selected = (int)type.GetMethod("Find", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(targets, new object[] { new Vector2(pose.Position.x, pose.Position.y) });
            Check(selected == world.EntityManager.GetComponentData<ObjectReferenceId>(wall).Value, "Map selection did not resolve the moved wall.");
            var compiler = type.Assembly.GetType("Sprint2.Programming.Compilation.WorldExpressionCompiler");
            var literal = compiler.GetMethod("Read", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null,
                new object[] { System.Xml.Linq.XElement.Parse("<block type='unit_kind_value' id='wall'><field name='KIND'>Wall</field></block>") });
            Check(((Sprint2.Programming.Model.Expressions.LiteralExpression<Sprint2.Programming.Model.Expressions.ObjectKind>)literal).Value
                == Sprint2.Programming.Model.Expressions.ObjectKind.Wall, "Wall kind does not compile.");
        }
        finally { World.DefaultGameObjectInjectionWorld = old; }
    }

    private static int Count(EntityManager manager, TerritoryOwner color)
    {
        using var query = manager.CreateEntityQuery(typeof(CellOwner));
        using var owners = query.ToComponentDataArray<CellOwner>(Allocator.Temp);
        int count = 0;
        foreach (var owner in owners) if (owner.Value == color) count++;
        return count;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

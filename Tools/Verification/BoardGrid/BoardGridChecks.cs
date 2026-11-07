using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Presentation.Arena;
using Sprint2.Presentation.Robots;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class BoardGridChecks
{
    private const string Game = "Assets/Game/";

    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        CheckCoverage();
        var main = ReadScene("Main", out bool closeMain);
        var map = ReadScene("WorldObjects", out bool closeMap);
        var simulation = ReadScene("Simulation", out bool closeSimulation);
        try
        {
            var mapRoots = map.GetRootGameObjects();
            var simulationRoots = simulation.GetRootGameObjects();
            CheckMain(main.GetRootGameObjects(), simulationRoots);
            var points = mapRoots.SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>()).ToArray();
            var walls = mapRoots.SelectMany(root => root.GetComponentsInChildren<ArenaCollisionAuthoring>()).ToArray();
            CheckScene(mapRoots, simulationRoots, points, walls);
            CheckBuildingArt();
            var occupancyTime = CheckBaking(mapRoots.Concat(simulationRoots).ToArray(), points, walls);
            return $"PASS: {walls.Length} contour colliders, {points.Length} aligned spawn points, wall and building coverage ({occupancyTime} ms), zone borders, sorting and navigation. No Play Mode.";
        }
        finally
        {
            if (closeSimulation) EditorSceneManager.CloseScene(simulation, true);
            if (closeMap) EditorSceneManager.CloseScene(map, true);
            if (closeMain) EditorSceneManager.CloseScene(main, true);
        }
    }

    private static void CheckCoverage()
    {
        using var world = new World("Wall coverage check");
        var manager = world.EntityManager;
        var partial = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
        var full = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
        manager.SetComponentData(full, new ArenaCell { Coordinate = new int2(2, 0) });
        var wall = manager.CreateEntity();
        var triangles = manager.AddBuffer<ArenaWallTriangle>(wall);
        var half = new ArenaWallTriangle { A = new float2(0, 0), B = new float2(1, 0), C = new float2(0, 1) };
        triangles.Add(half);
        triangles.Add(half);
        triangles.Add(new ArenaWallTriangle { A = new float2(2, 0), B = new float2(3, 0), C = new float2(2, 1) });
        triangles.Add(new ArenaWallTriangle { A = new float2(2, 1), B = new float2(3, 1), C = new float2(3, 0) });

        world.GetOrCreateSystemManaged<ArenaCellOccupancySystem>().Update();
        Check(!manager.GetComponentData<ArenaCell>(partial).Blocked, "Overlapping triangles double-count wall coverage.");
        Check(manager.GetComponentData<ArenaCell>(full).Blocked, "Two adjacent triangles do not cover a full cell.");
    }

    private static void CheckBuildingArt()
    {
        var paths = AssetDatabase.GetAllAssetPaths().Where(path => path.StartsWith(Game + "WorldObjects/") && path.EndsWith(".prefab"));
        var outside = new List<string>();
        foreach (string path in paths)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab.TryGetComponent<WorldObjectAuthoring>(out var authoring) || !ArenaPlacement.IsBuilding(authoring.Type)) continue;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>())
                {
                    var bounds = renderer.bounds;
                    var center = root.transform.position;
                    if (bounds.min.x < center.x - 1.001f || bounds.max.x > center.x + 1.001f ||
                        bounds.min.y < center.y - 1.001f || bounds.max.y > center.y + 1.001f)
                        outside.Add(root.name + "/" + renderer.name + " " + bounds);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        Check(outside.Count == 0, "Building art outside the 2x2 footprint: " + string.Join(", ", outside));
    }

    private static void CheckMain(GameObject[] roots, GameObject[] simulation)
    {
        var cells = roots.Single(root => root.GetComponent<ArenaCellsView>() != null);
        Check(cells.transform.position.z == ArenaRenderOrder.CellDepth &&
            cells.GetComponent<Renderer>().sortingLayerName == ArenaRenderOrder.Cells,
            "The scene overrides the cell render layer.");
        var mesh = cells.GetComponent<MeshFilter>().sharedMesh;
        Check(cells.GetComponent<ArenaCellsView>().Cells.Sum(item => item.VertexCount) == mesh.vertexCount,
            "The mesh contains additional cell overlays.");
        var bodies = simulation.SelectMany(root => root.GetComponentsInChildren<RobotBodyAuthoring>()).ToArray();
        foreach (var view in roots.SelectMany(root => root.GetComponentsInChildren<RobotEntityView>()))
        {
            var body = bodies.Single(robot => robot.Player == view.Player && robot.Slot == view.Slot);
            Check((Vector2)body.transform.position == (Vector2)view.transform.position, "Robot preview starts away from its body.");
            Check(view.GetComponent<SpriteRenderer>().sortingLayerName == ArenaRenderOrder.Objects, "Robot uses the wrong render layer.");
            Check(view.transform.lossyScale.x <= 0.601f && view.transform.lossyScale.y <= 0.601f,
                "Robot art is larger than its collider: " + view.transform.lossyScale);
        }
    }

    private static void CheckScene(GameObject[] roots, GameObject[] simulation, SpawnPointAuthoring[] points,
        ArenaCollisionAuthoring[] walls)
    {
        var arena = roots.Single(root => root.name == "Arena").transform;
        Check(arena.Find("Floor").position == new Vector3(0, 0, ArenaRenderOrder.FloorDepth), "Floor has an offset.");
        Check(arena.Find("Grid").position == new Vector3(0, 0, ArenaRenderOrder.GridDepth), "Grid has an offset.");
        Check(walls.Length == 7, "Expected seven walls in the current map.");
        foreach (var wall in walls)
        {
            var transform = wall.transform;
            var collider = wall.GetComponent<UnityEngine.MeshCollider>();
            Check(collider != null && collider.sharedMesh != null && collider.providesContacts, "Missing wall collider: " + wall.name);
            Check(transform.position == ArenaPlacement.Snap(transform.position, 2), "Off-grid wall: " + wall.name);
            Check(transform.position.z == ArenaRenderOrder.WallDepth, "Wrong wall depth: " + wall.name);
        }

        foreach (var wall in walls.Where(item => item.name.EndsWith("East") || item.name.EndsWith("West")))
        {
            var vertices = wall.GetComponent<MeshFilter>().sharedMesh.vertices
                .Select(vertex => wall.transform.TransformPoint(vertex))
                .Select(vertex => new Vector2(Mathf.Abs(vertex.x), Mathf.Abs(vertex.y))).ToArray();
            foreach (var corner in new[] { new Vector2(5, 3.5f), new Vector2(6.5f, 2), new Vector2(14.5f, 2),
                         new Vector2(6.5f, 5), new Vector2(14.5f, 5), new Vector2(13, 6.5f), new Vector2(16, 6.5f) })
                Check(vertices.Any(vertex => (vertex - corner).sqrMagnitude < 0.00000001f),
                    $"Straight wall edge is off the grid at {corner}: {wall.name}.");
        }

        foreach (var point in points)
        {
            var position = point.transform.position;
            Check(position == ArenaPlacement.Snap(position, ArenaPlacement.Side(point.Type)) && position.z == 0, "Off-grid point: " + point.name);
            var zone = point.GetComponent<BuildingZoneAuthoring>();
            if (zone == null) continue;
            var border = zone.Border.transform.position;
            Check(new Vector2(border.x, border.y) == new Vector2(position.x, position.y), "Zone center mismatch: " + point.name);
            Check(border.z == ArenaRenderOrder.ZoneDepth, "Wrong zone depth: " + point.name);
            float inner = zone.Config.SideCells * 0.5f + ZoneBounds.BorderOutset;
            Check(zone.Border.sharedMesh.vertices.All(vertex => Mathf.Abs(vertex.x) >= inner - 0.0001f
                && Mathf.Abs(vertex.y) >= inner - 0.0001f), "Zone border covers cells: " + point.name);
        }

        foreach (var robot in simulation.SelectMany(root => root.GetComponentsInChildren<RobotBodyAuthoring>()))
            Check(robot.transform.position == ArenaPlacement.Snap(robot.transform.position, 1), "Off-grid robot: " + robot.name);

        var layers = SortingLayer.layers.Select(layer => layer.name).ToArray();
        Check(Array.IndexOf(layers, ArenaRenderOrder.Field) < Array.IndexOf(layers, ArenaRenderOrder.Cells)
            && Array.IndexOf(layers, ArenaRenderOrder.Cells) < Array.IndexOf(layers, ArenaRenderOrder.Zones)
            && Array.IndexOf(layers, ArenaRenderOrder.Zones) < Array.IndexOf(layers, ArenaRenderOrder.Objects)
            && Array.IndexOf(layers, ArenaRenderOrder.Objects) < Array.IndexOf(layers, ArenaRenderOrder.RaisedAbilities),
            "Arena sorting layers are out of order.");
        var navData = AssetDatabase.LoadAssetAtPath<NavMeshData>(Game + "Robots/Navigation/Assets/ArenaNavigation.asset");
        var navigation = NavMesh.AddNavMeshData(navData);
        try { Check(NavMesh.CalculateTriangulation().vertices.Length > 0, "Empty navigation."); }
        finally { navigation.Remove(); }
    }

    private static long CheckBaking(GameObject[] roots, SpawnPointAuthoring[] points, ArenaCollisionAuthoring[] walls)
    {
        using var store = new BlobAssetStore(128);
        using var world = new World("Board grid check", WorldFlags.Conversion);
        var assembly = typeof(Baker<>).Assembly;
        var settingsType = assembly.GetType("Unity.Entities.BakingSettings", true);
        var settings = Activator.CreateInstance(settingsType);
        settingsType.GetProperty("BlobAssetStore").SetValue(settings, store);
        assembly.GetType("Unity.Entities.BakingUtility", true)
            .GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { world, roots, settings });
        var manager = world.EntityManager;

        using var wallQuery = manager.CreateEntityQuery(typeof(PhysicsCollider), typeof(ArenaWallTriangle));
        Check(wallQuery.CalculateEntityCount() == walls.Length, "Wall physics and occupancy differ after baking.");
        using var wallEntities = wallQuery.ToEntityArray(Allocator.Temp);
        foreach (var wall in walls)
        {
            var entity = wallEntities.ToArray().Single(candidate => manager.GetName(candidate) == wall.name);
            var pose = manager.GetComponentData<LocalTransform>(entity);
            var collider = manager.GetComponentData<PhysicsCollider>(entity).Value;
            var point = wall.GetComponent<UnityEngine.MeshCollider>().sharedMesh.vertices[0];
            point.z = 0;
            float3 local = pose.InverseTransformPoint(wall.transform.TransformPoint(point));
            Check(collider.Value.CalculateDistance(new PointDistanceInput
            {
                Position = local,
                MaxDistance = 0.002f,
                Filter = CollisionFilter.Default
            }, out _), "Wall collider moved away from the visible outline: " + wall.name);
        }
        using var pointQuery = manager.CreateEntityQuery(typeof(SpawnPoint));
        using var pointEntities = pointQuery.ToEntityArray(Allocator.Temp);
        foreach (var entity in pointEntities)
        {
            var point = manager.GetComponentData<SpawnPoint>(entity);
            point.Probability = 1;
            manager.SetComponentData(entity, point);
        }
        world.GetOrCreateSystemManaged<InitialWorldSpawnSystem>().Update();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        world.GetOrCreateSystemManaged<ArenaCellOccupancySystem>().Update();
        watch.Stop();
        world.GetOrCreateSystemManaged<PermanentZoneColorSystem>().Update();
        world.GetOrCreateSystemManaged<ZoneCellCountSystem>().Update();

        using var cellQuery = manager.CreateEntityQuery(typeof(ArenaCell), typeof(CellOwner));
        using var cells = cellQuery.ToComponentDataArray<ArenaCell>(Allocator.Temp);
        using var owners = cellQuery.ToComponentDataArray<CellOwner>(Allocator.Temp);
        var available = new HashSet<int2>();
        var blocked = new HashSet<int2>();
        var wallCells = new HashSet<int2>();
        for (int i = 0; i < cells.Length; i++)
        {
            if (cells[i].OccupiedByWall) wallCells.Add(cells[i].Coordinate);
            if (cells[i].Blocked)
            {
                blocked.Add(cells[i].Coordinate);
                Check(owners[i].Value == TerritoryOwner.Neutral, "An occupied cell received paint.");
            }
            else available.Add(cells[i].Coordinate);
        }

        CheckWallMasks(wallCells);
        Check(blocked.Count > 0 && available.Count > 0, "Missing blocked or paintable cells.");
        var paintType = typeof(ArenaCell).Assembly.GetType("Sprint2.WorldObjects.Paint.PaintTerritory", true);
        var paint = Activator.CreateInstance(paintType, manager);
        var canPaint = paintType.GetMethod("CanPaint");
        Check(blocked.All(cell => !(bool)canPaint.Invoke(paint, new object[] { cell, TerritoryOwner.Red })),
            "A brush can paint an occupied cell.");
        foreach (var cell in new[] { new int2(5, 3), new int2(5, -4), new int2(-6, 3), new int2(-6, -4) })
            Check((bool)canPaint.Invoke(paint, new object[] { cell, TerritoryOwner.Red }),
                $"The exposed part of a cell at a rounded wall cap cannot be painted: {cell}.");

        using var robotQuery = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(PhysicsCollider),
            typeof(PhysicsVelocity), typeof(LocalTransform));
        Check(robotQuery.CalculateEntityCount() == 4, "Missing physical robots.");
        using var robotPoses = robotQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
        Check(robotPoses.ToArray().All(pose => pose.Position.z == 0 && available.Contains(CellCoordinates.FromPosition(pose.Position.xy))),
            "A robot starts off the field or inside an occupied cell.");
        int buildings = 0;
        foreach (var entity in pointEntities)
        {
            var point = manager.GetComponentData<SpawnPoint>(entity);
            if (!ArenaPlacement.IsBuilding(point.Type)) continue;
            var building = point.SpawnedEntity;
            Check(manager.Exists(building), "Missing building instance.");
            var pose = manager.GetComponentData<LocalTransform>(building);
            var collider = manager.GetComponentData<PhysicsCollider>(building).Value;
            Check(collider.Value.Type == ColliderType.Box && math.all(collider.Value.CalculateAabb().Extents.xy * pose.Scale == 2),
                "Building collider is not 2x2.");
            foreach (var robot in robotPoses)
            {
                var gap = math.max(0, math.abs(robot.Position.xy - pose.Position.xy) - 1);
                Check(math.length(gap) >= 0.55f, "A robot starts overlapping a building.");
            }
            int2 minimum = (int2)pose.Position.xy - 1;
            for (int y = 0; y < 2; y++)
            for (int x = 0; x < 2; x++)
            {
                Check(blocked.Contains(minimum + new int2(x, y)), "Building footprint is off the field or paintable: " + point.ObjectId);
                Check(!wallCells.Contains(minimum + new int2(x, y)), "Building footprint overlaps a wall: " + point.ObjectId);
            }

            if (manager.HasComponent<BuildingZone>(entity))
            {
                var zone = manager.GetComponentData<BuildingZone>(entity);
                Check(math.all((float2)zone.Minimum + zone.SideCells * 0.5f == pose.Position.xy), "Baked zone center mismatch.");
                Check(zone.TotalCells == available.Count(cell => math.all(cell >= zone.Minimum) &&
                    math.all(cell < zone.Minimum + zone.SideCells)), "Zone counts blocked cells.");
            }
            buildings++;
        }

        Check(buildings == points.Count(point => ArenaPlacement.IsBuilding(point.Type)), "Missing building points after baking.");
        Check(blocked.Count > buildings * 4, "Walls did not block any cells outside building footprints.");
        return watch.ElapsedMilliseconds;
    }

    private static void CheckWallMasks(HashSet<int2> wallCells)
    {
        for (int x = 5; x <= 15; x++)
        for (int y = 1; y <= 8; y++)
        {
            bool occupied = wallCells.Contains(new int2(x, y));
            Check(occupied == wallCells.Contains(new int2(x, -y - 1)) &&
                occupied == wallCells.Contains(new int2(-x - 1, y)) &&
                occupied == wallCells.Contains(new int2(-x - 1, -y - 1)),
                $"Matching wall blocks cover different cells at ({x}, {y}).");
        }

        for (int x = 8; x <= 12; x++)
        {
            Check(!wallCells.Contains(new int2(x, 1)) && !wallCells.Contains(new int2(x, 5)),
                $"A straight wall edge occupies the neighboring row at x = {x}.");
            for (int y = 2; y <= 4; y++)
                Check(wallCells.Contains(new int2(x, y)), $"Missing wall cell at ({x}, {y}).");
        }

        Check(wallCells.Contains(new int2(6, 3)), "The fully covered cell inside the cap is paintable.");
    }

    private static Scene ReadScene(string name, out bool opened)
    {
        string path = Game + "Scenes/" + name + ".unity";
        var scene = SceneManager.GetSceneByPath(path);
        opened = !scene.IsValid() || !scene.isLoaded;
        return opened ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : scene;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

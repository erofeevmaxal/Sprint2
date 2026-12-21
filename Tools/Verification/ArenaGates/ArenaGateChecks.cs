using System;
using System.Linq;
using System.Reflection;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Selection;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Rendering;
using Sprint2.Presentation.Affiliation;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ArenaGateChecks
{
    const float Dt = 1f / 60;

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only.");
        var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/WorldObjects.unity", OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        var blocks = roots.SelectMany(r => r.GetComponentsInChildren<WallAuthoring>()).ToArray();
        Check(blocks.Length == 6 && blocks.All(b => PrefabUtility.IsPartOfPrefabInstance(b)), "Block prefab count");
        Check(blocks.Select(b => b.ObjectId).Distinct().Count() == 6 && blocks.Any(b => b.ObjectId == 20010), "Block IDs");
        foreach (var b in blocks)
        {
            var p = b.transform.position;
            Check(blocks.Any(other => ((Vector2)(p + other.transform.position)).sqrMagnitude < 0.0001f), "Block location");
            var r = b.GetComponent<MeshRenderer>();
            Check(Mathf.Abs(r.bounds.size.x - 3.71151f * 0.76f) < 0.001f && r.sharedMaterial.mainTexture != null, "Block appearance");
        }

        var trim = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Arena/Dividers/Meshes/PivotGateTrim.asset");
        var vertices = trim.vertices;
        foreach (int ringIndex in new[] { 112, 136, 244, 268, 292, 316, 340, 364 })
        {
            var center = (vertices[ringIndex] + vertices[ringIndex + 12]) / 2;
            float ringRadius = Vector3.Distance(vertices[ringIndex], center);
            Check(ringRadius > 0.1f && vertices.Skip(ringIndex).Take(24).All(v =>
                Mathf.Abs(Vector3.Distance(v, center) - ringRadius) < 0.0001f), "Round gate hubs " + ringIndex);
        }

        var cells = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Arena/Cells/Assets/ArenaCells.prefab");
        PrefabUtility.InstantiatePrefab(cells, scene);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Match/Prefabs/RobotPush.prefab");
        var robot = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        using var store = new BlobAssetStore(128);
        using var world = new World("Gate and block verification", WorldFlags.Conversion);
        var assembly = typeof(Baker<>).Assembly;
        var settings = Activator.CreateInstance(assembly.GetType("Unity.Entities.BakingSettings", true));
        settings.GetType().GetProperty("BlobAssetStore").SetValue(settings, store);
        assembly.GetType("Unity.Entities.BakingUtility", true)
            .GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { world, scene.GetRootGameObjects(), settings });

        var em = world.EntityManager;
        using var walls = em.CreateEntityQuery(typeof(Wall), typeof(WallPaint), typeof(PhysicsCollider), typeof(PhysicsMass));
        using var dividers = em.CreateEntityQuery(typeof(ArenaDivider), typeof(PhysicsCollider), typeof(ArenaWallTriangle));
        using var gates = em.CreateEntityQuery(typeof(PivotGate));
        using var robots = em.CreateEntityQuery(typeof(RobotIdentity), typeof(PhysicsCollider), typeof(ProgramExecutor));
        using var figures = walls.ToEntityArray(Allocator.Temp);
        using var parts = dividers.ToEntityArray(Allocator.Temp);
        using var turns = gates.ToEntityArray(Allocator.Temp);
        Check(figures.Length == 6 && parts.Length == 10 && turns.Length == 4, "Baked object counts");
        foreach (var side in new[] { -1, 1 })
        {
            Check(parts.Any(e => math.distance(em.GetComponentData<LocalTransform>(e).Position.xy,
                new float2(7.3f, -0.45f) * side) < 0.001f), "Cross wall");
            Check(turns.Any(e => math.distance(em.GetComponentData<LocalTransform>(e).Position.xy,
                new float2(10.6f, -7.94f) * side) < 0.001f), "North/south gate");
        }
        Check(turns.Count(e => em.GetComponentData<PivotGate>(e).Horizontal) == 2, "Two horizontal gates");
        int area = CheckTerritory(world);
        CheckClearance(em, parts, turns, figures);
        foreach (var gate in turns)
        {
            var aabb = em.GetComponentData<PhysicsCollider>(gate).Value.Value.CalculateAabb();
            Check(math.abs(aabb.Extents.x - 1.4f) < 0.001f, "Gate thickness");
        }
        foreach (var e in parts)
            Check(!em.HasComponent<Wall>(e) && !em.HasComponent<WallPaint>(e) &&
                em.GetComponentData<PhysicsMass>(e).InverseMass == 0, "Divider must be fixed and unpaintable");
        foreach (var e in figures)
            Check(em.GetComponentData<PhysicsMass>(e).InverseMass > 0 &&
                em.GetComponentData<WallPaint>(e).Capacity > 0, "Mobile paintable block");

        var block = figures.First(e => em.GetComponentData<ObjectReferenceId>(e).Value == 20010);
        Check(turns.Select(e => em.GetComponentData<ObjectReferenceId>(e).Value).OrderBy(id => id)
            .SequenceEqual(new[] { 31001, 31002, 31003, 31004 }), "Selectable gates");
        var material = world.GetOrCreateSystemManaged<AffiliationMaterialSystem>();
        var original = em.GetComponentData<WallPaint>(block);
        float4 ColorAt(int blue, int red)
        {
            em.SetComponentData(block, new WallPaint { Capacity = 10, Blue = blue, Red = red });
            material.Update();
            return em.GetComponentData<URPMaterialPropertyBaseColor>(block).Value;
        }
        var neutral = ColorAt(0, 0);
        var partial = ColorAt(2, 0);
        var blueTint = ColorAt(10, 0);
        var redTint = ColorAt(0, 10);
        Check(neutral.x > partial.x && partial.x > blueTint.x && blueTint.z > blueTint.x &&
            redTint.x > redTint.z && redTint.x > neutral.x, "Paint-dependent block material");
        em.SetComponentData(block, original);

        var pusher = robots.GetSingletonEntity();
        var attack = em.GetComponentData<RobotAttack>(pusher);
        Check(attack.Kind == RobotKind.Push && attack.Cooldown > 1, "Push profile");
        var execution = em.GetComponentObject<ProgramExecution>(pusher);
        string xml = "<xml><block type='unit_state'><field name='NAME'>main</field><field name='INITIAL'>TRUE</field>" +
            "<field name='DEFAULT'>TRUE</field><next><block type='unit_shoot' id='test'/></next></block></xml>";
        Check(BlockProgramCompiler.TryCompile(xml, out var program, out var error), error?.Message);
        execution.SetProgram(program);
        var runner = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        var swivel = world.GetOrCreateSystemManaged<PivotGateSystem>();
        var geometry = world.GetOrCreateSystemManaged<WallGeometrySystem>();
        var start = em.GetComponentData<LocalTransform>(block);
        var deployment = world.GetOrCreateSystemManaged<DeploymentSystem>();
        Check(Placement(deployment, start.Position.xy) == "Blocked", "Placement inside a square");
        Check(Placement(deployment, new float2(-7, 9)) == "Open", "Placement outside a square");
        var radius = robot.GetComponent<UnityEngine.SphereCollider>().radius;
        float halfBlock = em.GetComponentData<PhysicsCollider>(block).Value.Value.CalculateAabb().Max.x;
        var left = start.Position - new float3(halfBlock + radius, 0, 0.1f);
        em.SetComponentData(pusher, LocalTransform.FromPositionRotation(left, quaternion.RotateZ(math.PIHALF)));

        // Integrate the commanded velocities in free space without starting a game or the physics loop.
        for (int i = 0; i < 80; i++)
        {
            world.SetTime(new TimeData(i * (double)Dt, Dt));
            runner.Update();
            Integrate(em, block);
            Integrate(em, pusher);
        }
        float travel = em.GetComponentData<LocalTransform>(block).Position.x - start.Position.x;
        Check(math.abs(travel - radius * 4) < 0.01f, "Block travel " + travel);
        Check(math.length(em.GetComponentData<PhysicsVelocity>(block).Linear) < 0.05f, "Block should brake");
        Check(em.GetComponentData<RobotAttack>(pusher).Paint == attack.Paint - attack.Cost, "Cooldown was bypassed");

        int time = 2;
        foreach (var gate in turns)
        {
            // Each pair of pushes is independent. Edit Mode does not run paint regeneration.
            em.SetComponentData(pusher, attack);
            var initial = em.GetComponentData<LocalTransform>(gate);
            var state = em.GetComponentData<PivotGate>(gate);
            bool cross = state.Horizontal;
            float sign = initial.Position.x < 0 ? 1 : -1;
            var lane = initial.Position.xy + (cross ? new float2(-3.45f, 0) : new float2(0, 3.45f)) * sign;
            foreach (int side in new[] { -1, 1 })
            {
                var test = state;
                test.Push(cross ? new float2(2, 0) : new float2(0, 2),
                    cross ? new float2(0, side) : new float2(-side, 0));
                Check(test.Horizontal != cross && test.RemainingAngle == side * math.PIHALF,
                    "Gate must turn in either direction");
            }
            Check(Placement(deployment, lane) == "Blocked", "Closed gate allowed placement");
            for (int i = 0; i < 2; i++)
            {
                bool horizontal = i == 0 ? cross : !cross;
                var offset = horizontal ? new float3(-2, radius + 0.7f, 0) : new float3(-radius - 0.7f, 2, 0);
                var rotation = quaternion.RotateZ((horizontal ? 0 : math.PIHALF) + (sign < 0 ? math.PI : 0));
                em.SetComponentData(pusher, LocalTransform.FromPositionRotation(initial.Position + offset * sign, rotation));
                world.SetTime(new TimeData(time, Dt));
                execution.SetProgram(program);
                runner.Update();
                Check(em.GetComponentData<PivotGate>(gate).Horizontal == !horizontal,
                    $"Gate at {initial.Position} did not toggle at {time}s, ready at {em.GetComponentData<RobotAttack>(pusher).ReadyAt}");
                for (int j = 0; j < 55; j++)
                {
                    swivel.Update();
                    Integrate(em, gate);
                }
                geometry.Update();
                var pose = em.GetComponentData<LocalTransform>(gate);
                Check(math.distance(initial.Position, pose.Position) < 0.001f, "Pivot moved");
                var axis = math.abs(math.rotate(pose.Rotation, new float3(0, 1, 0)));
                Check((horizontal ? axis.y : axis.x) > 0.99999f &&
                    em.GetComponentData<PhysicsVelocity>(gate).Angular.z == 0, "Not locked on an axis");
                Check(Placement(deployment, lane) == (i == 0 ? "Open" : "Blocked"), "Gate placement did not update");
                time += 2;
            }
        }
        return $"PASS: 6 paintable blocks (width {2 * halfBlock:F4}), 6 walls, 4 gates open and close, both directions work. {area} cells per team.";
    }

    private static int CheckTerritory(World world)
    {
        var em = world.EntityManager;
        world.GetOrCreateSystemManaged<ArenaCellOccupancySystem>().Update();
        var system = world.GetOrCreateSystemManaged<StartingTerritorySystem>();
        system.Update();
        using var cells = em.CreateEntityQuery(typeof(ArenaCell), typeof(CellOwner));
        using var entities = cells.ToEntityArray(Allocator.Temp);
        int blue = 0, red = 0;
        foreach (var e in entities)
        {
            var cell = em.GetComponentData<ArenaCell>(e);
            if (cell.Blocked) continue;
            var color = em.GetComponentData<CellOwner>(e).Value;
            int edge = cell.Coordinate.y >= 0 ? -4 : 4;
            Check(color == (cell.Coordinate.x < edge ? TerritoryOwner.Blue : TerritoryOwner.Red), "Cell " + cell.Coordinate);
            if (color == TerritoryOwner.Blue) blue++;
            else red++;
        }
        Check(blue > 0 && blue == red, $"Uneven halves: {blue}, {red}");
        return blue;
    }

    private static void CheckClearance(EntityManager em, NativeArray<Entity> parts, NativeArray<Entity> gates,
        NativeArray<Entity> blocks)
    {
        using var bases = em.CreateEntityQuery(typeof(StartingTerritory), typeof(PhysicsCollider));
        using var homes = bases.ToEntityArray(Allocator.Temp);
        Check(homes.Length == 2, "Two base colliders");
        foreach (var block in blocks)
        {
            float width = em.GetComponentData<PhysicsCollider>(block).Value.Value.CalculateAabb().Extents.x;
            Check(math.abs(width - 3.71151f * 0.76f) < 0.02f, $"Block collider width {width}, scale {em.GetComponentData<LocalTransform>(block).Scale}");
        }
        foreach (var gate in gates)
        {
            var pose = em.GetComponentData<LocalTransform>(gate);
            bool cross = em.GetComponentData<PivotGate>(gate).Horizontal;
            foreach (var obstacle in parts.Concat(blocks).Concat(homes))
            {
                if (gate == obstacle) continue;
                for (int step = 0; step <= 90; step++)
                {
                    float angle = math.radians((cross ? 90 : 0) - step);
                    Check(Gap(em, obstacle, gate, pose.Position, angle) > 0,
                        $"Gate {pose.Position} hits {em.GetComponentData<LocalTransform>(obstacle).Position} at {step}");
                }
            }
        }
    }

    private static string Placement(DeploymentSystem deployment, float2 point)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var clearance = typeof(DeploymentSystem).GetMethod("ReadClearance", flags).Invoke(deployment, null);
        return clearance.GetType().GetMethod("Check", flags).Invoke(clearance, new object[] { point, Type.Missing }).ToString();
    }

    private static float Gap(EntityManager em, Entity part, Entity block, float3 position, float angle)
    {
        var pose = em.GetComponentData<LocalTransform>(part);
        var body = new RigidBody
        {
            Collider = em.GetComponentData<PhysicsCollider>(part).Value,
            WorldFromBody = new RigidTransform(pose.Rotation, pose.Position), Scale = pose.Scale
        };
        var input = new ColliderDistanceInput(em.GetComponentData<PhysicsCollider>(block).Value,
            1, new RigidTransform(quaternion.RotateZ(angle), position), 1);
        return body.CalculateDistance(input, out DistanceHit hit) ? hit.Distance : 1;
    }

    private static void Integrate(EntityManager em, Entity entity)
    {
        var pose = em.GetComponentData<LocalTransform>(entity);
        var velocity = em.GetComponentData<PhysicsVelocity>(entity);
        pose.Position += velocity.Linear * Dt;
        pose.Rotation = math.mul(pose.Rotation, quaternion.RotateZ(velocity.Angular.z * Dt));
        em.SetComponentData(entity, pose);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

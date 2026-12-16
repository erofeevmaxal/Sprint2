using System;
using System.Linq;
using System.Reflection;
using Sprint2.Arena;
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
        Check(blocks.Length == 4 && blocks.All(b => PrefabUtility.IsPartOfPrefabInstance(b)), "Block prefab count");
        Check(blocks.Select(b => b.ObjectId).Distinct().Count() == 4 && blocks.Any(b => b.ObjectId == 20010), "Block IDs");
        foreach (var b in blocks)
        {
            var p = b.transform.position;
            Check(Mathf.Abs(p.x) == 10 && Mathf.Abs(p.y) == 9, "Block location");
            var r = b.GetComponent<MeshRenderer>();
            Check(Mathf.Abs(r.bounds.size.x - 3.71151f) < 0.001f && r.sharedMaterial.mainTexture != null, "Block appearance");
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
        Check(figures.Length == 4 && parts.Length == 5 && turns.Length == 2, "Baked object counts");
        CheckClosedSeams(em, parts);
        Check(turns.Select(e => em.GetComponentData<LocalTransform>(e).Position.y).OrderBy(y => y)
            .SequenceEqual(new[] { -6.5f, 6.5f }), "Gate symmetry");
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
            .SequenceEqual(new[] { 31001, 31002 }), "Selectable gates");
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
        var left = start.Position - new float3(3.711513f / 2 + radius, 0, 0.1f);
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
        Check(em.GetComponentData<RobotAttack>(pusher).Stamina == attack.Stamina - attack.Cost, "Cooldown was bypassed");

        int time = 2;
        foreach (var gate in turns)
        {
            var initial = em.GetComponentData<LocalTransform>(gate);
            Check(math.abs(initial.Position.x) < 0.001f && math.abs(initial.Rotation.value.z) < 0.001f, "Initial gate");
            Check(Gap(em, gate, block, initial.Position, 0) < 0, "Vertical gate does not close the gap");
            var lane = initial.Position.xy - new float2(0, 3.45f);
            Check(Placement(deployment, lane) == "Blocked", "Closed gate allowed placement");
            for (int i = 0; i < 2; i++)
            {
                var offset = i == 0 ? new float3(-radius - 0.7f, 2, -0.1f) : new float3(2, radius + 0.7f, -0.1f);
                var rotation = i == 0 ? quaternion.RotateZ(math.PIHALF) : quaternion.identity;
                em.SetComponentData(pusher, LocalTransform.FromPositionRotation(initial.Position + offset, rotation));
                world.SetTime(new TimeData(time, Dt));
                execution.SetProgram(program);
                runner.Update();
                Check(em.GetComponentData<PivotGate>(gate).Horizontal == (i == 0),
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
                Check((i == 0 ? axis.x : axis.y) > 0.99999f &&
                    em.GetComponentData<PhysicsVelocity>(gate).Angular.z == 0, "Not locked on an axis");
                Check(Placement(deployment, lane) == (i == 0 ? "Open" : "Blocked"), "Gate placement did not update");
                time += 2;
                if (i != 0) continue;
                foreach (float side in new[] { -1f, 1f })
                foreach (float angle in new[] { 0f, math.PI / 4 })
                foreach (var part in parts)
                for (int step = -32; step <= 32; step++)
                {
                    float3 p = pose.Position + new float3(step * 0.25f, side * 3.45f, 0);
                    Check(Gap(em, part, block, p, angle) > 0, "Insufficient block clearance at " + p);
                }
            }
        }
        return $"PASS: 4 baked blocks, dynamic material colors, 3 fixed spans, both gates open and close on Push. All four lanes clear at 0 and 45 degrees. Free stroke {travel:F3}, cooldown {attack.Cooldown:F1}s.";
    }

    private static void CheckClosedSeams(EntityManager em, NativeArray<Entity> parts)
    {
        var bodies = parts.Select(part =>
        {
            var pose = em.GetComponentData<LocalTransform>(part);
            return new RigidBody
            {
                Collider = em.GetComponentData<PhysicsCollider>(part).Value,
                WorldFromBody = new RigidTransform(pose.Rotation, pose.Position),
                Scale = pose.Scale
            };
        }).ToArray();

        foreach (float seam in new[] { -12.7f, -0.3f, 0.3f, 12.7f })
        for (int step = -10; step <= 10; step++)
        {
            float y = seam + step * 0.01f;
            var ray = new RaycastInput
            {
                Start = new float3(2, y, 0),
                End = new float3(-2, y, 0),
                Filter = CollisionFilter.Default
            };
            Check(bodies.Any(body => body.CastRay(ray)), "Open seam at y=" + y);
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

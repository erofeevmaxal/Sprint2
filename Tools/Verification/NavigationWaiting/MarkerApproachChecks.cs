using System;
using System.Collections.Generic;
using Sprint2.Arena;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class MarkerApproachChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only");
        var sources = new List<NavMeshBuildSource>
        {
            new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box, size = new Vector3(30, 1, 26),
                transform = Matrix4x4.Translate(new Vector3(0, -0.5f, 0))
            },
            new NavMeshBuildSource
            {
                // Match the 0.2-high obstacle surface used by ArenaNavigationSources.
                shape = NavMeshBuildSourceShape.Box, size = new Vector3(4, 0.4f, 8),
                transform = Matrix4x4.identity, area = 1
            }
        };
        var data = NavMeshBuilder.BuildNavMeshData(ArenaNavigationSettings.Create(), sources,
            new Bounds(Vector3.zero, new Vector3(34, 10, 30)), Vector3.zero, Quaternion.identity);
        var instance = NavMesh.AddNavMeshData(data);
        try
        {
            CheckRoute(-9, -2.02f);
            CheckRoute(-9, 2.02f);
            CheckRoute(9, -2.02f);
            CheckRoute(-9, -2.45f);
            CheckRoute(-9, -6);
            return "Passed: sight occlusion, reachable markers on both sides, approach around a block, arrival and normal marker.";
        }
        finally
        {
            instance.Remove();
            UnityEngine.Object.DestroyImmediate(data);
        }
    }

    private static void CheckRoute(float start, float goal)
    {
        using var world = new World("Marker clearance checks");
        var em = world.EntityManager;
        var walls = em.AddBuffer<ArenaWallTriangle>(em.CreateEntity());
        var a = new float2(-2, -4);
        var b = new float2(2, -4);
        var c = new float2(2, 4);
        var d = new float2(-2, 4);
        walls.Add(new ArenaWallTriangle { A = a, B = b, C = c });
        walls.Add(new ArenaWallTriangle { A = a, B = c, C = d });

        var robot = em.CreateEntity(typeof(LocalTransform), typeof(PhysicsVelocity), typeof(RobotMotion),
            typeof(ProgramExecutor), typeof(ActionProgress), typeof(NavigateIntent), typeof(MoveIntent), typeof(TurnIntent));
        em.SetComponentData(robot, new ProgramExecutor { Robot = robot });
        em.SetComponentData(robot, LocalTransform.FromPosition(new float3(start, 0, 0)));
        em.SetComponentData(robot, new RobotMotion { Speed = 4, TurnSpeed = math.PI, AccelerationTime = 0.2f });
        em.AddComponentObject(robot, new RobotRoute());
        var execution = new ProgramExecution();
        em.AddComponentObject(robot, execution);
        var book = new RuleBook();
        var marker = book.Place(new Vector2(goal, 0));
        var draft = book.Add();
        var see = new RuleLine
        {
            Test = new RuleBlock(BlockKind.Enemy) { Target = RuleTarget.Point, Point = marker.Id },
            Actions = { new RuleBlock(BlockKind.Stop) }
        };
        draft.Lines.Add(see);
        var runner = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        var navigation = world.GetOrCreateSystemManaged<NavigateToObjectSystem>();
        var completion = world.GetOrCreateSystemManaged<ProgramActionCompletionSystem>();
        execution.SetProgram(RuleCompiler.Compile(draft, book));
        runner.Update();
        if (execution.Stopped != (start * goal > 0)) throw new Exception("Incorrect visibility across wall");

        draft.Lines.Clear();
        draft.Lines.Add(new RuleLine
        {
            Test = new RuleBlock(BlockKind.AtPoint) { Point = marker.Id, Amount = 1 },
            Actions = { new RuleBlock(BlockKind.Stop) }
        });
        draft.Lines.Add(new RuleLine
        {
            Test = new RuleBlock(BlockKind.Always),
            Actions = { new RuleBlock(BlockKind.Move) { Target = RuleTarget.Point, Point = marker.Id } }
        });
        execution.SetProgram(RuleCompiler.Compile(draft, book));
        const float dt = 1f / 60;
        for (int tick = 0; tick < 1800; tick++)
        {
            world.SetTime(new TimeData(tick * dt, dt));
            runner.Update();
            navigation.Update();
            var pose = em.GetComponentData<LocalTransform>(robot);
            pose.Position += em.GetComponentData<PhysicsVelocity>(robot).Linear * dt;
            em.SetComponentData(robot, pose);
            completion.Update();
            if (math.abs(pose.Position.x) < 3 && math.abs(pose.Position.y) < 4)
                throw new Exception("Route crossed the block");
            if (execution.Warning != null) throw new Exception(execution.Warning);
            if (execution.LastActionResult != null && !execution.LastActionSucceeded)
            {
                NavMesh.SamplePosition(new Vector3(goal, 0, 0), out var end, 3, NavMesh.AllAreas);
                NavMesh.SamplePosition(new Vector3(start, 0, 0), out var from, 3, NavMesh.AllAreas);
                var path = new NavMeshPath();
                NavMesh.CalculatePath(from.position, end.position, NavMesh.AllAreas, path);
                throw new Exception($"Route failed {start} to {goal} at {pose.Position}: {execution.LastActionResult}, " +
                    $"projected {end.position} offset {end.distance}, path {path.status}");
            }
            if (!execution.Stopped) continue;

            float error = math.distance(pose.Position.xy, (float2)marker.Position);
            if (error > (goal == -6 ? 0.14f : 1.76f)) throw new Exception($"Incorrect arrival {error}");
            return;
        }
        throw new Exception($"Did not reach {goal} from {start}: {em.GetComponentData<LocalTransform>(robot).Position}");
    }
}

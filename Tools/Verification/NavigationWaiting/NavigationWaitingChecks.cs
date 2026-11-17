using System;
using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.WorldObjects.Selection;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class NavigationWaitingChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only.");
        var data = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/Game/Robots/Navigation/Assets/ArenaNavigation.asset");
        var instance = NavMesh.AddNavMeshData(data);
        try
        {
            return CheckRoute(new float3(11.5f, -12.5f, 0)) + "\n"
                + CheckRoute(new float3(-11.5f, -12.5f, 0));
        }
        finally { instance.Remove(); }
    }

    private static string CheckRoute(float3 destination)
    {
        using var world = new World("Navigation waiting verification");
        var manager = world.EntityManager;
        var robotCollider = Unity.Physics.SphereCollider.Create(new SphereGeometry { Radius = 0.55f }, CollisionFilter.Default);
        var targetCollider = Unity.Physics.SphereCollider.Create(new SphereGeometry { Radius = 0.25f }, CollisionFilter.Default);
        try
        {
            var robot = manager.CreateEntity(typeof(LocalTransform), typeof(PhysicsVelocity), typeof(RobotMotion), typeof(PhysicsCollider));
            manager.SetComponentData(robot, LocalTransform.FromPosition(new float3(-19.5f, 1.5f, 0)));
            manager.SetComponentData(robot, new PhysicsCollider { Value = robotCollider });
            manager.SetComponentData(robot, new RobotMotion { Speed = 4, TurnSpeed = math.PI, AccelerationTime = 0.2f });
            var target = manager.CreateEntity(typeof(LocalTransform), typeof(PhysicsCollider), typeof(ObjectReferenceId), typeof(ColorAffiliation));
            manager.SetComponentData(target, LocalTransform.FromPosition(destination));
            manager.SetComponentData(target, new PhysicsCollider { Value = targetCollider });
            manager.SetComponentData(target, new ObjectReferenceId { Value = 307 });
            var executor = manager.CreateEntity(typeof(ProgramExecutor), typeof(ActionProgress), typeof(NavigateIntent), typeof(MoveIntent), typeof(TurnIntent));
            manager.SetComponentData(executor, new ProgramExecutor { Robot = robot });
            manager.SetComponentEnabled<NavigateIntent>(executor, false);
            manager.SetComponentEnabled<MoveIntent>(executor, false);
            manager.SetComponentEnabled<TurnIntent>(executor, false);
            manager.AddComponentObject(executor, new RobotRoute());
            var body = new SequenceCommand("body", new List<Command>
            {
                new TargetMovementCommand("first", new ObjectExpression("target", ObjectQuery.Reference, 307), navigate: true),
                new TargetMovementCommand("second", new LiteralExpression<PositionValue>("point", new PositionValue(4.5f, 0.5f)), navigate: true)
            });
            var execution = new ProgramExecution();
            execution.SetProgram(new RobotProgram(new Dictionary<string, ProgramState>
            {
                ["Main"] = new ProgramState("state", "Main", body)
            }, "Main", "Main"));
            manager.AddComponentObject(executor, execution);
            var runner = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
            var navigation = world.GetOrCreateSystemManaged<NavigateToObjectSystem>();
            var completion = world.GetOrCreateSystemManaged<ProgramActionCompletionSystem>();
            const float dt = 1f / 60;
            for (int tick = 0; tick < 12000; tick++)
            {
                world.SetTime(new TimeData(tick * dt, dt));
                runner.Update();
                if (execution.Warning != null) throw new Exception(execution.Warning);
                if (execution.SourceBlockId == "second")
                {
                    float distance = math.distance(manager.GetComponentData<LocalTransform>(robot).Position, destination);
                    if (!execution.LastActionSucceeded || distance > 0.831f)
                        throw new Exception($"Second block started before arrival: distance={distance}, result={execution.LastActionResult}");
                    var next = manager.GetComponentData<NavigateIntent>(executor);
                    if (!execution.Waiting || !next.FixedPoint || math.distance(next.Point, new float2(4.5f, 0.5f)) > 0.001f)
                        throw new Exception("Second navigation request was not started.");
                    return $"PASS: target={destination}, first arrived after {tick} ticks before second navigation started.";
                }
                if (execution.SourceBlockId != "first" || !execution.Waiting)
                    throw new Exception("First navigation did not retain program waiting.");
                navigation.Update();
                var pose = manager.GetComponentData<LocalTransform>(robot);
                pose.Position += manager.GetComponentData<PhysicsVelocity>(robot).Linear * dt;
                manager.SetComponentData(robot, pose);
                completion.Update();
            }
            throw new Exception("Navigation did not finish.");
        }
        finally { robotCollider.Dispose(); targetCollider.Dispose(); }
    }
}

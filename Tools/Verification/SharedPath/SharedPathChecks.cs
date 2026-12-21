using System;
using System.Collections.Generic;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.AI;

public static class SharedPathChecks
{
    static readonly List<string> failures = new();

    public static string Run()
    {
        failures.Clear();
        CheckLane(24);
        CheckLane(5.6f);
        if (failures.Count > 0) throw new Exception(string.Join(" / ", failures));
        return "Passed shared patrols";
    }

    static void CheckLane(float width)
    {
        var sources = new List<NavMeshBuildSource>
        {
            new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box, size = new Vector3(40, 1, width),
                transform = Matrix4x4.Translate(new Vector3(0, -.5f, 0))
            }
        };
        var mesh = NavMeshBuilder.BuildNavMeshData(ArenaNavigationSettings.Create(), sources,
            new Bounds(Vector3.zero, new Vector3(44, 10, 28)), Vector3.zero, Quaternion.identity);
        var instance = NavMesh.AddNavMeshData(mesh);
        try
        {
            if (width > 10)
            {
                Patrol(12, 2.4f, crowd: true);
                Patrol(12, 2.4f, crowd: true, park: true);
            }
            else Patrol(10, 2.3f, crowd: true, park: true, wall: true);
            Patrol(2, 2.2f);
            Patrol(4, 2.4f);
            Patrol(6, 2.3f);
            Patrol(2, 2.2f, true);
        }
        finally
        {
            instance.Remove();
            UnityEngine.Object.DestroyImmediate(mesh);
        }
    }

    static void Patrol(int count, float spacing, bool straddle = false, bool crowd = false, bool park = false, bool wall = false)
    {
        using var world = new World("Shared patrol", WorldFlags.Editor);
        var em = world.EntityManager;
        var nav = world.GetOrCreateSystemManaged<NavigateToObjectSystem>();
        var robots = new Entity[count];
        var visits = new int[count];
        void Request(int i)
        {
            int vertex = visits[i] % 2;
            em.SetComponentData(robots[i], new NavigateIntent
            {
                FixedPoint = true, Point = new float2(crowd ? (vertex == 0 ? -7 : 0) : (vertex == 0 ? 8 : -8), wall ? 1.1f : 0),
                PathId = 1, Vertex = vertex, AvoidObstacles = true, StopDistance = .1f
            });
            em.SetComponentData(robots[i], new ActionProgress { Status = ActionStatus.Requested });
        }

        for (int i = 0; i < count; i++)
        {
            var e = robots[i] = em.CreateEntity(typeof(RobotIdentity), typeof(ProgramExecutor), typeof(LocalTransform),
                typeof(NavigateIntent), typeof(ActionProgress), typeof(RobotMotion), typeof(PhysicsVelocity));
            em.SetComponentData(e, new RobotMotion { Radius = 1.1f, Speed = 4, TurnSpeed = math.PI, AccelerationTime = .2f });
            float x = straddle ? 7 + i * spacing : 4 - i * spacing;
            var start = crowd ? new float3(-10 - i / 3 * spacing, (i % 3 - 1) * spacing, 0) : new float3(x,0,0);
            if (wall) start = new float3(-9 - i / 2 * spacing, (i % 2 - .5f) * spacing, 0);
            em.SetComponentData(e, LocalTransform.FromPositionRotation(start,quaternion.RotateZ(math.PI/2)));
            em.SetComponentData(e, new ProgramExecutor { Robot = e });
            em.AddComponentObject(e, new ProgramExecution());
            em.AddComponentObject(e, new RobotRoute());
            Request(i);
        }

        const float dt = .02f;
        for (int tick = 0; tick < 2000; tick++)
        {
            world.SetTime(new TimeData(tick * dt, dt));
            nav.Update();
            for (int i = 0; i < count; i++)
            {
                var e = robots[i];
                var pose = em.GetComponentData<LocalTransform>(e);
                var velocity = em.GetComponentData<PhysicsVelocity>(e).Linear;
                if (!crowd && !straddle && tick == 0 && (i == 0 ? velocity.x <= 0 : velocity.x > em.GetComponentData<PhysicsVelocity>(robots[0]).Linear.x))
                    throw new Exception("Incorrect queue order");
                pose.Position += velocity * dt;
                em.SetComponentData(e, pose);
                if (!em.IsComponentEnabled<NavigateIntent>(e) || em.GetComponentData<ActionProgress>(e).Status != ActionStatus.Completed) continue;
                if (!em.GetComponentObject<ProgramExecution>(e).LastActionSucceeded) throw new Exception("Failed route");
                visits[i]++;
                if (park && visits[i] == 2) em.SetComponentEnabled<NavigateIntent>(e, false);
                else Request(i);
            }
        }
        if (Array.Exists(visits, n => n < (park ? 2 : 4)))
            failures.Add($"Park={park} visits " + string.Join(",", visits) + " " +
                string.Join(" ", Array.ConvertAll(robots, e => {
                    var p = em.GetComponentData<LocalTransform>(e).Position;
                    return $"{p.x:F1}:{p.y:F1}";
                })));
    }
}

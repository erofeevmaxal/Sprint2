using System.Collections.Generic;
using System.Text;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.WorldObjects.Walls;
using Sprint2.WorldObjects.Selection;
using System.Reflection;
using Unity.Mathematics;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.AI;

public static class InspectRobotRoute
{
    public static string Run()
    {
        var report = new StringBuilder();
        report.AppendLine("Playing: " + Application.isPlaying);
        foreach (var world in World.All)
        {
            if (!world.IsCreated) continue;
            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(ProgramExecution), typeof(ProgramExecutor));
            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                var robot = manager.GetComponentData<ProgramExecutor>(entity).Robot;
                var identity = manager.GetComponentData<RobotIdentity>(robot);
                if (identity.Player != 0 || identity.Slot != 0) continue;
                var execution = manager.GetComponentObject<ProgramExecution>(entity);
                report.AppendLine($"{world.Name}: robot={manager.GetComponentData<LocalTransform>(robot).Position}, block={execution.SourceBlockId}, result={execution.LastActionResult}");
            }
        }
        foreach (var body in Object.FindObjectsByType<RobotBodyAuthoring>(FindObjectsSortMode.None))
            if (body.Player == 0 && body.Slot == 0) report.AppendLine("Authoring robot: " + body.transform.position);
        foreach (var wall in Object.FindObjectsByType<WallAuthoring>(FindObjectsSortMode.None))
            if (wall.ObjectId == 20102)
            {
                report.AppendLine("Target: " + wall.transform.position + " scale=" + wall.transform.lossyScale);
                report.AppendLine("Mesh: " + wall.GetComponent<MeshFilter>().sharedMesh.bounds);
                foreach (var nav in Object.FindObjectsByType<ArenaNavigationAuthoring>(FindObjectsSortMode.None))
                {
                    var instance = NavMesh.AddNavMeshData(nav.Data);
                    try
                    {
                        bool sampled = NavMesh.SamplePosition(SmoothNavigationPath.ToNav(wall.transform.position), out var hit, 10, NavMesh.AllAreas);
                        report.AppendLine($"Sample target: {sampled}, point={hit.position}, distance={hit.distance}");
                        foreach (var body in Object.FindObjectsByType<RobotBodyAuthoring>(FindObjectsSortMode.None))
                        {
                            if (body.Player != 0 || body.Slot != 0) continue;
                            var points = new List<Vector3>();
                            report.AppendLine("Path with distance 1: " + SmoothNavigationPath.Build(body.transform.position, wall.transform.position, 1, points));
                            foreach (var world in World.All)
                            {
                                if (!world.IsCreated || world.Name != "Editor World") continue;
                                var manager = world.EntityManager;
                                Entity robot = Entity.Null, target = Entity.Null;
                                using var robots = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(LocalTransform));
                                using var robotEntities = robots.ToEntityArray(Allocator.Temp);
                                foreach (var entity in robotEntities)
                                {
                                    var identity = manager.GetComponentData<RobotIdentity>(entity);
                                    if (identity.Player == 0 && identity.Slot == 0) robot = entity;
                                }
                                using var objects = manager.CreateEntityQuery(typeof(ObjectReferenceId), typeof(LocalTransform));
                                using var objectEntities = objects.ToEntityArray(Allocator.Temp);
                                foreach (var entity in objectEntities)
                                    if (manager.GetComponentData<ObjectReferenceId>(entity).Value == 20102) target = entity;
                                var type = typeof(RobotMotion).Assembly.GetType("Sprint2.Robots.Navigation.TargetContactDistance");
                                var args = new object[] { manager, robot, target, default(float3), 0f };
                                bool found = (bool)type.GetMethod("TryGetApproach", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
                                var contact = (float3)args[3];
                                bool built = found && SmoothNavigationPath.Build(body.transform.position, contact, 0, points, 0.5f);
                                report.AppendLine($"Contact={contact}, gap={args[4]}, corrected path={built}, points={points.Count}");
                                bool contactSample = NavMesh.SamplePosition(SmoothNavigationPath.ToNav(contact), out var contactHit, 0.8f, NavMesh.AllAreas);
                                bool startSample = NavMesh.SamplePosition(SmoothNavigationPath.ToNav(body.transform.position), out var startHit, 0.8f, NavMesh.AllAreas);
                                var raw = new NavMeshPath();
                                bool rawBuilt = startSample && contactSample && NavMesh.CalculatePath(startHit.position, contactHit.position, NavMesh.AllAreas, raw);
                                report.AppendLine($"Contact sample={contactSample} {contactHit.position} distance={contactHit.distance}; start sample={startSample}; raw={rawBuilt} {raw.status}, corners={raw.corners.Length}");
                                if (!built) throw new System.Exception(report.ToString());
                            }
                        }
                    }
                    finally { instance.Remove(); }
                }
            }
        return report.ToString();
    }
}

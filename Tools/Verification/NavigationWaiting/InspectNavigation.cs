using System.Collections.Generic;
using System.Text;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.WorldObjects.Selection;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.AI;

public static class InspectNavigation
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
                var executor = manager.GetComponentData<ProgramExecutor>(entity);
                if (executor.Player != 0 || executor.ProgramSlot != 0) continue;
                var execution = manager.GetComponentObject<ProgramExecution>(entity);
                report.AppendLine($"{world.Name}: block={execution.SourceBlockId}, waiting={execution.Waiting}, result={execution.LastActionResult}");
            }
        }
        foreach (var navigation in Object.FindObjectsByType<ArenaNavigationAuthoring>(FindObjectsSortMode.None))
        {
            var instance = NavMesh.AddNavMeshData(navigation.Data);
            try
            {
                foreach (var robot in Object.FindObjectsByType<RobotBodyAuthoring>(FindObjectsSortMode.None))
                {
                    if (robot.Player != 0 || robot.Slot != 0) continue;
                    foreach (var spawn in Object.FindObjectsByType<Sprint2.Arena.Spawning.SpawnPointAuthoring>(FindObjectsSortMode.None))
                    {
                        if (spawn.ObjectId != 307 && spawn.ObjectId != 303) continue;
                        var points = new List<Vector3>();
                        bool built = SmoothNavigationPath.Build(robot.transform.position, spawn.transform.position, 0.1f, points);
                        report.AppendLine($"{spawn.ObjectId} {spawn.name}: {robot.transform.position} -> {spawn.transform.position}, built={built}, points={points.Count}");
                    }
                }
            }
            finally { instance.Remove(); }
        }
        return report.ToString();
    }
}

using System;
using Newtonsoft.Json.Linq;
using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Combat;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Selection;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

public static class ObservePlayMode
{
    public static string Run()
    {
        var report = new JObject
        {
            ["capturedAtUtc"] = DateTime.UtcNow.ToString("O"),
            ["playMode"] = EditorApplication.isPlaying,
            ["paused"] = EditorApplication.isPaused,
            ["frame"] = Time.frameCount
        };
        var world = World.DefaultGameObjectInjectionWorld;
        if (!EditorApplication.isPlaying || world == null || !world.IsCreated)
        {
            report["status"] = "No live default ECS world in Play Mode.";
            return report.ToString();
        }

        var manager = world.EntityManager;
        report["world"] = world.Name;
        report["simulationSeconds"] = world.Time.ElapsedTime;
        using var matchQuery = manager.CreateEntityQuery(ComponentType.ReadOnly<MatchState>());
        if (matchQuery.TryGetSingleton<MatchState>(out var match))
        {
            report["round"] = match.RoundNumber;
            report["running"] = match.Running;
            report["finished"] = match.Finished;
        }

        using var projectileQuery = manager.CreateEntityQuery(ComponentType.ReadOnly<PaintProjectile>());
        using var projectiles = projectileQuery.ToComponentDataArray<PaintProjectile>(Allocator.Temp);
        report["activeProjectilesTotal"] = projectiles.Length;
        var robots = new JArray();
        report["commonRobots"] = robots;
        using var robotQuery = manager.CreateEntityQuery(ComponentType.ReadOnly<RobotIdentity>(),
            ComponentType.ReadOnly<RobotAttack>(), ComponentType.ReadOnly<LocalTransform>());
        using var entities = robotQuery.ToEntityArray(Allocator.Temp);
        foreach (var robot in entities)
        {
            var attack = manager.GetComponentData<RobotAttack>(robot);
            if (attack.Kind != RobotKind.Common) continue;
            var identity = manager.GetComponentData<RobotIdentity>(robot);
            var pose = manager.GetComponentData<LocalTransform>(robot);
            var forward = math.rotate(pose.Rotation, new float3(0, -1, 0)).xy;
            float heading = math.degrees(math.atan2(forward.x, forward.y));
            if (heading < 0) heading += 360;
            int liveBullets = 0;
            foreach (var projectile in projectiles)
                if (projectile.Source == robot) liveBullets++;

            var row = new JObject
            {
                ["entity"] = $"{robot.Index}:{robot.Version}",
                ["player"] = identity.Player,
                ["robotSlot"] = identity.Slot,
                ["position"] = new JObject { ["x"] = pose.Position.x, ["y"] = pose.Position.y },
                ["headingDegreesClockwiseFromUp"] = heading,
                ["stamina"] = attack.Stamina,
                ["maxStamina"] = attack.MaxStamina,
                ["attackReadyInSeconds"] = Math.Max(0, attack.ReadyAt - world.Time.ElapsedTime),
                ["activeProjectilesFromRobot"] = liveBullets
            };
            robots.Add(row);
            if (manager.HasComponent<ObjectReferenceId>(robot))
                row["objectId"] = manager.GetComponentData<ObjectReferenceId>(robot).Value;
            if (manager.HasComponent<CombatHealth>(robot))
            {
                var health = manager.GetComponentData<CombatHealth>(robot);
                row["health"] = health.Current;
                row["onEnemyTerritory"] = health.OnEnemyTerritory;
            }
            if (manager.HasComponent<ProgramExecutor>(robot))
                row["programSlot"] = manager.GetComponentData<ProgramExecutor>(robot).ProgramSlot;
            if (!manager.HasComponent<ProgramExecution>(robot)) continue;

            var execution = manager.GetComponentObject<ProgramExecution>(robot);
            row["programAssigned"] = execution.Program != null;
            row["state"] = execution.CurrentState;
            row["sourceBlockId"] = execution.SourceBlockId;
            row["waitingForAction"] = execution.Waiting;
            row["warning"] = execution.Warning;
            row["lastAction"] = execution.LastActionResult;
            row["lastActionSucceeded"] = execution.LastActionSucceeded;
            if (manager.HasComponent<ActionProgress>(robot))
            {
                var action = manager.GetComponentData<ActionProgress>(robot);
                row["actionStatus"] = action.Status.ToString();
                row["actionTravelled"] = action.Travelled;
                row["collided"] = action.Collided;
            }
            var frames = new JArray();
            foreach (var frame in execution.Frames)
                frames.Add(new JObject
                {
                    ["sequenceBlockId"] = frame.Sequence.SourceBlockId,
                    ["nextCommandIndex"] = frame.Index,
                    ["remainingIterations"] = frame.Remaining,
                    ["loopBlockId"] = frame.LoopSource
                });
            row["executionFrames"] = frames;
        }
        report["status"] = "Read-only snapshot. Projectile counts are currently alive, not total shots fired.";
        return report.ToString();
    }
}

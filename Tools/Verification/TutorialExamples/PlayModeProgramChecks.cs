using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Combat;
using Sprint2.WorldObjects.Paint;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

// Invoke separate entries through run_script. This observes the real game; never calls System.Update.
// Stop only removes the observer: the normally deployed robot remains in the current round.
public static class PlayModeProgramChecks
{
    private const string Key = "Sprint2.Tutorial.PlayModeProgramChecks";
    public static object Deploy() => Dispatch("deploy");
    public static object AssignShooter() => Dispatch("shooter");
    public static object AssignRoute() => Dispatch("route");
    public static object Inspect() => Dispatch("inspect");
    public static object Stop() => Dispatch("stop");

    private static object Dispatch(string command)
    {
        // Each run_script invocation emits another assembly. A BCL delegate keeps the first
        // observer reachable without casting its private type across those assemblies.
        var handler = AppDomain.CurrentDomain.GetData(Key) as Func<string, object>;
        if (handler == null)
        {
            if (command != "deploy") return new { status = "not_started", next = "Deploy" };
            var probe = new Probe();
            handler = probe.Handle;
            AppDomain.CurrentDomain.SetData(Key, handler);
        }
        object result = handler(command);
        if (command == "stop") AppDomain.CurrentDomain.SetData(Key, null);
        return result;
    }

    private sealed class Probe
    {
        private readonly World world;
        private readonly Entity match;
        private readonly int player, round, kind;
        private readonly int2 cell;
        private readonly HashSet<Entity> existing = new();
        private readonly List<double> attacks = new(), waits = new();
        private readonly HashSet<Entity> projectiles = new();
        private readonly List<string> blocks = new();
        private static readonly FieldInfo ResumeAt = typeof(ProgramExecution).GetField("ResumeAt", BindingFlags.Instance | BindingFlags.NonPublic);
        private Entity robot;
        private RobotProgram previousProgram;
        private string phase = "new", message, lastBlock;
        private bool listening, assigning, newSnapshot, collided;
        private double deadline, lastTime = -1, readyAt, idleAt = double.NaN;
        private int moves, turns;
        private float travelled, rotated;
        private float2 origin, previousPosition;
        private quaternion previousRotation;
        private EntityManager Manager => world.EntityManager;

        internal Probe()
        {
            Require(EditorApplication.isPlaying && !EditorApplication.isPaused, "Enter the running Main scene first.");
            world = World.DefaultGameObjectInjectionWorld;
            Require(world != null && world.IsCreated, "No simulation world yet.");
            using var query = Manager.CreateEntityQuery(typeof(MatchState), typeof(LocalMatchSettings));
            Require(query.CalculateEntityCount() == 1, "Match is not loaded; StartMenu alone is insufficient.");
            match = query.GetSingletonEntity();
            var state = Manager.GetComponentData<MatchState>(match);
            Require(state.Running && !state.Finished, "Wait for an active round.");
            round = state.RoundNumber;
            player = Manager.GetComponentData<LocalMatchSettings>(match).Player;
            var roster = Manager.GetBuffer<RobotRosterEntry>(match, true);
            kind = -1;
            for (int i = 0; i < roster.Length; i++)
                if (Manager.HasComponent<RobotAttack>(roster[i].Prefab)
                    && Manager.GetComponentData<RobotAttack>(roster[i].Prefab).Kind == RobotKind.Common) { kind = i; break; }
            Require(kind >= 0, "Common is missing from the roster.");
            Require(Manager.GetBuffer<PlayerDeployment>(match, true)[player].Elixir >= roster[kind].Cost, "Wait for enough elixir; this check does not refill it.");
            using var robots = Manager.CreateEntityQuery(typeof(RobotIdentity), typeof(LocalTransform));
            using var entities = robots.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities) existing.Add(entity);
            cell = FindCell();
        }

        internal object Handle(string command)
        {
            if (command == "stop") { Unsubscribe(); message = "Observer stopped; robot/program left in the live round."; }
            else if (command == "deploy" && phase == "new")
            {
                world.GetExistingSystemManaged<DeploymentSystem>().Deploy(player, kind, cell);
                phase = "deploying";
                Subscribe();
            }
            else if (command == "shooter" || command == "route")
            {
                Require(robot != Entity.Null && Manager.Exists(robot), "Poll Inspect until deployment appears.");
                Require(Manager.GetComponentData<MatchState>(match).RoundNumber == round, "Round changed; Stop and Deploy again.");
                string path = "Assets/Game/Programming/Examples/" + (command == "shooter" ? "Shooter" : "ShortRoute") + ".xml";
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                Require(asset != null && BlockProgramCompiler.TryCompile(asset.text, out _, out _), "Example cannot compile.");
                previousProgram = Manager.GetComponentObject<ProgramExecution>(robot).Program;
                var pose = Manager.GetComponentData<LocalTransform>(robot);
                origin = previousPosition = pose.Position.xy;
                previousRotation = pose.Rotation;
                readyAt = Manager.GetComponentData<RobotAttack>(robot).ReadyAt;
                attacks.Clear(); waits.Clear(); projectiles.Clear(); blocks.Clear();
                moves = turns = 0; travelled = rotated = 0; lastBlock = null; idleAt = double.NaN;
                assigning = true; newSnapshot = collided = false; phase = command; message = null;
                // -1 deliberately leaves this diagnostic snapshot unbound to the user's editor tabs.
                world.GetExistingSystemManaged<DeploymentSystem>().Assign(player, robot, -1, asset.text);
                Subscribe();
            }
            return Report();
        }

        private void Subscribe()
        {
            deadline = EditorApplication.timeSinceStartup + 90;
            if (listening) return;
            EditorApplication.update += Observe;
            listening = true;
        }

        private void Unsubscribe() { EditorApplication.update -= Observe; listening = false; }

        private void Observe()
        {
            try
            {
                if (!EditorApplication.isPlaying || !world.IsCreated || World.DefaultGameObjectInjectionWorld != world)
                { message = "Play Mode/world ended."; Unsubscribe(); return; }
                if (EditorApplication.timeSinceStartup > deadline)
                { message = "Observation limit reached (90 seconds); evidence retained."; Unsubscribe(); return; }
                if (!Manager.Exists(match) || Manager.GetComponentData<MatchState>(match).RoundNumber != round
                    || !Manager.GetComponentData<MatchState>(match).Running)
                { message = "Round ended/changed; evidence is incomplete."; Unsubscribe(); return; }
                double now = world.Time.ElapsedTime;
                if (now == lastTime) return;
                lastTime = now;
                if (robot == Entity.Null)
                {
                    using var query = Manager.CreateEntityQuery(typeof(RobotIdentity), typeof(LocalTransform));
                    using var entities = query.ToEntityArray(Allocator.Temp);
                    foreach (var candidate in entities)
                        if (!existing.Contains(candidate) && Manager.GetComponentData<RobotIdentity>(candidate).Player == player
                            && math.distance(Manager.GetComponentData<LocalTransform>(candidate).Position.xy, CellCoordinates.Center(cell)) < 0.1f)
                        { robot = candidate; phase = "deployed"; break; }
                    return;
                }
                if (!Manager.Exists(robot)) { message = "Robot no longer exists."; Unsubscribe(); return; }
                if (phase != "shooter" && phase != "route") return;
                var execution = Manager.GetComponentObject<ProgramExecution>(robot);
                if (assigning)
                {
                    if (ReferenceEquals(execution.Program, previousProgram)) return;
                    assigning = false; newSnapshot = true;
                }
                if (execution.Warning != null) { message = execution.Warning; Unsubscribe(); return; }
                var attack = Manager.GetComponentData<RobotAttack>(robot);
                if (attack.ReadyAt > readyAt)
                {
                    if (attacks.Count < 32) attacks.Add(attack.ReadyAt - attack.Cooldown);
                    readyAt = attack.ReadyAt;
                }
                using (var bullets = Manager.CreateEntityQuery(typeof(PaintProjectile)))
                using (var entities = bullets.ToEntityArray(Allocator.Temp))
                    foreach (var bullet in entities)
                        if (Manager.GetComponentData<PaintProjectile>(bullet).Source == robot) projectiles.Add(bullet);
                string block = execution.SourceBlockId;
                if (block != lastBlock)
                {
                    if (blocks.Count < 64) blocks.Add($"{now:F3}: {execution.CurrentState}/{block}");
                    if (block == "route_move") moves++;
                    if (block == "route_turn") turns++;
                    lastBlock = block;
                }
                double resume = (double)ResumeAt.GetValue(execution);
                if (!double.IsNaN(resume) && waits.Count < 32 && !waits.Contains(resume)) waits.Add(resume);
                if (phase != "route") return;
                var pose = Manager.GetComponentData<LocalTransform>(robot);
                travelled += math.distance(previousPosition, pose.Position.xy);
                float3 oldRight = math.rotate(previousRotation, new float3(1, 0, 0));
                float3 newRight = math.rotate(pose.Rotation, new float3(1, 0, 0));
                float angle = math.atan2(newRight.y, newRight.x) - math.atan2(oldRight.y, oldRight.x);
                rotated += math.degrees(math.atan2(math.sin(angle), math.cos(angle)));
                previousPosition = pose.Position.xy; previousRotation = pose.Rotation;
                collided |= Manager.GetComponentData<ActionProgress>(robot).Collided;
                if (execution.CurrentState == "update" && double.IsNaN(idleAt)) idleAt = now;
            }
            catch (Exception error) { message = error.ToString(); Unsubscribe(); }
        }

        private object Report()
        {
            bool alive = world.IsCreated && robot != Entity.Null && Manager.Exists(robot);
            var pose = alive ? Manager.GetComponentData<LocalTransform>(robot) : default;
            var execution = alive ? Manager.GetComponentObject<ProgramExecution>(robot) : null;
            double idle = alive && !double.IsNaN(idleAt) ? world.Time.ElapsedTime - idleAt : 0;
            var intervals = attacks.Skip(1).Select((time, index) => time - attacks[index]).ToArray();
            bool shooterEvidence = phase == "shooter" && intervals.Length >= 2 && intervals.All(value => value >= 0.95)
                && waits.Count >= 2 && projectiles.Count > 0;
            bool routeEvidence = phase == "route" && moves == 4 && turns == 4 && idle >= 3 && !collided
                && math.abs(travelled - 4) < 0.25f && math.abs(rotated + 360) < 5
                && math.distance(origin, pose.Position.xy) < 0.2f && !Manager.IsComponentEnabled<MoveIntent>(robot)
                && !Manager.IsComponentEnabled<TurnIntent>(robot);
            return new
            {
                phase, observing = listening, assigning, newSnapshot, message,
                evidence = alive && newSnapshot && !assigning && execution.Warning == null && message == null
                    && (shooterEvidence || routeEvidence) ? "PASS" : "NOT_YET_PROVEN",
                note = "Sampled live ECS state; missed fast transitions yield incomplete evidence. No UI actions or balance changes.",
                player, round, cell = new { x = cell.x, y = cell.y }, robot = robot.ToString(), alive,
                position = new { x = pose.Position.x, y = pose.Position.y }, state = execution?.CurrentState,
                sourceBlock = execution?.SourceBlockId, warning = execution?.Warning,
                enemyTerritory = alive && Manager.GetComponentData<CombatHealth>(robot).OnEnemyTerritory,
                attackTimes = attacks.ToArray(), attackIntervals = intervals, observedProjectiles = projectiles.Count,
                waitDeadlines = waits.ToArray(), moves, turns, travelled, rotated, idleSeconds = idle, collided,
                blockTrace = blocks.ToArray()
            };
        }

        private int2 FindCell()
        {
            using var query = Manager.CreateEntityQuery(typeof(ArenaCell), typeof(CellOwner));
            using var entities = query.ToEntityArray(Allocator.Temp);
            var free = new HashSet<int2>();
            var owner = player == 0 ? TerritoryOwner.Blue : TerritoryOwner.Red;
            foreach (var entity in entities)
            {
                var item = Manager.GetComponentData<ArenaCell>(entity);
                if (!item.Blocked && Manager.GetComponentData<CellOwner>(entity).Value == owner) free.Add(item.Coordinate);
            }
            foreach (var candidate in free.OrderBy(item => math.lengthsq(CellCoordinates.Center(item))))
            {
                bool clear = true;
                for (int x = -3; x <= 3 && clear; x++)
                    for (int y = -3; y <= 3; y++)
                        if (!free.Contains(candidate + new int2(x, y))) { clear = false; break; }
                if (clear && existing.All(entity => math.distance(Manager.GetComponentData<LocalTransform>(entity).Position.xy,
                    CellCoordinates.Center(candidate)) >= 5)) return candidate;
            }
            throw new InvalidOperationException("No clear friendly 7x7 patch away from robots; no deployment submitted.");
        }
    }

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

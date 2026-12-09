using System;
using System.Collections.Generic;
using System.Linq;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Presentation.Tutorial;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Model;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

// Real deployment/assignment APIs, followed by read-only observation. No input simulation or forced ECS ticks.
public static class PracticePlayModeChecks
{
    private const string Key = "Sprint2.Tutorial.PracticePlayModeChecks";

    public static object Start()
    {
        (AppDomain.CurrentDomain.GetData(Key) as Func<string, object>)?.Invoke("stop");
        var probe = new Probe();
        AppDomain.CurrentDomain.SetData(Key, new Func<string, object>(probe.Handle));
        return probe.Handle("start");
    }

    public static object Inspect() => Existing()("inspect");
    public static object Stop() => Existing()("stop");
    private static Func<string, object> Existing() => AppDomain.CurrentDomain.GetData(Key) as Func<string, object>
        ?? throw new InvalidOperationException("Call Start first in unpaused Main Play Mode.");

    private sealed class Probe
    {
        private readonly World world;
        private readonly Entity match;
        private readonly int player, round, kind;
        private readonly int2 cell;
        private readonly HashSet<long> previousRobots = new();
        private readonly TutorialPracticeReader reader = new();
        private readonly TutorialPracticeState practice = new();
        private readonly List<string> passed = new();
        private readonly List<double> attacks = new();
        private readonly string shooterXml, routeXml;
        private Entity robot;
        private PracticeRobotSample latest;
        private string phase = "READY", error;
        private bool listening, shooterDone, routeDone;
        private double deadline, lastTime = double.NaN, readyAt;
        private float travelled, rotated;
        private EntityManager Manager => world.EntityManager;

        internal Probe()
        {
            Require(EditorApplication.isPlaying && !EditorApplication.isPaused, "Use unpaused Main Play Mode.");
            world = World.DefaultGameObjectInjectionWorld;
            Require(world != null && world.IsCreated, "Simulation world is missing.");
            using var query = Manager.CreateEntityQuery(typeof(MatchState), typeof(LocalMatchSettings));
            Require(query.CalculateEntityCount() == 1, "Wait for Main to load.");
            match = query.GetSingletonEntity();
            var state = Manager.GetComponentData<MatchState>(match);
            Require(state.Running && !state.Finished, "Wait for an active round.");
            round = state.RoundNumber;
            player = Manager.GetComponentData<LocalMatchSettings>(match).Player;
            var roster = Manager.GetBuffer<RobotRosterEntry>(match, true);
            kind = -1;
            for (int i = 0; i < roster.Length; i++)
                if (roster[i].Prefab != Entity.Null && Manager.HasComponent<RobotAttack>(roster[i].Prefab)
                    && Manager.GetComponentData<RobotAttack>(roster[i].Prefab).Kind == RobotKind.Common)
                { kind = i; break; }
            Require(kind >= 0, "Common is missing from the roster.");
            Require(Manager.GetBuffer<PlayerDeployment>(match, true)[player].Elixir >= roster[kind].Cost,
                "Wait for deployment elixir; this check does not refill it.");
            cell = FindCell();
            shooterXml = Example("Shooter", PracticeProgramKind.Shooter);
            routeXml = Example("ShortRoute", PracticeProgramKind.Route);
            foreach (var sample in reader.Read().Robots) previousRobots.Add(sample.RobotKey);
        }

        internal object Handle(string command)
        {
            if (command == "start" && phase == "READY")
            {
                world.GetExistingSystemManaged<DeploymentSystem>().Deploy(player, kind, cell);
                phase = "DEPLOYING";
                deadline = EditorApplication.timeSinceStartup + 90;
                EditorApplication.update += Observe;
                listening = true;
            }
            if (command == "stop" && listening) Finish("STOPPED");
            return new
            {
                phase, observing = listening, shooterDone, routeDone, passed = passed.ToArray(), error,
                practice = practice.Status.ToString(), practice.CompletedSteps, practice.TotalSteps,
                robot = robot.ToString(), position = new { x = latest.Position.x, y = latest.Position.y },
                latest.State, latest.BlockId, latest.Warning, attacks = attacks.ToArray(),
                attackIntervals = attacks.Skip(1).Select((time, index) => time - attacks[index]).ToArray(),
                travelled, rotated,
                scope = "Real DeploymentSystem APIs and runtime practice reader/state; no user documents, physical input or balance edits. Robot remains in the live round."
            };
        }

        private void Observe()
        {
            try
            {
                Require(EditorApplication.isPlaying && world.IsCreated && World.DefaultGameObjectInjectionWorld == world,
                    "Play Mode/world ended.");
                Require(EditorApplication.timeSinceStartup < deadline, "Timed out after 90 seconds.");
                var frame = reader.Read();
                Require(frame.Ready && frame.Running && !frame.Finished && frame.Round == round, "Round ended or changed.");
                if (frame.Time == lastTime) return;
                lastTime = frame.Time;
                if (phase == "DEPLOYING")
                {
                    var deployed = frame.Robots.FirstOrDefault(sample => sample.IsCommon
                        && !previousRobots.Contains(sample.RobotKey)
                        && Vector2.Distance(sample.Position, new Vector2(cell.x + 0.5f, cell.y + 0.5f)) < 0.1f);
                    if (deployed.RobotKey == 0) return;
                    robot = new Entity { Index = (int)(uint)deployed.RobotKey, Version = (int)(deployed.RobotKey >> 32) };
                    Require(Manager.Exists(robot) && deployed.Program == null, "Deployed robot was not initially unassigned.");
                    latest = deployed;
                    readyAt = deployed.AttackReadyAt;
                    passed.Add("Reader observed own unassigned Common after ordinary deployment");
                    Begin(TutorialExercise.Shooter, shooterXml, frame);
                    return;
                }

                Require(Manager.Exists(robot), "Diagnostic robot was destroyed.");
                long key = ((long)(uint)robot.Version << 32) | (uint)robot.Index;
                var sample = frame.Robots.FirstOrDefault(item => item.RobotKey == key);
                Require(sample.RobotKey == key, "Reader lost the diagnostic robot.");
                Require(sample.Warning == null, sample.Warning ?? "Program warning.");
                if (phase == "SHOOTER" && sample.AttackReadyAt > readyAt)
                {
                    var attack = Manager.GetComponentData<RobotAttack>(robot);
                    attacks.Add(sample.AttackReadyAt - attack.Cooldown);
                    readyAt = sample.AttackReadyAt;
                }
                if (phase == "ROUTE")
                {
                    travelled += Vector2.Distance(latest.Position, sample.Position);
                    rotated += Mathf.DeltaAngle(latest.Heading, sample.Heading);
                }
                latest = sample;
                practice.Observe(frame);
                Require(practice.Status != TutorialPracticeStatus.Interrupted, "Practice was interrupted.");
                if (practice.Status != TutorialPracticeStatus.Completed) return;
                if (phase == "SHOOTER")
                {
                    Require(sample.ProgramKind == PracticeProgramKind.Shooter && attacks.Count >= 3,
                        "Shooter completed without enough live attack evidence.");
                    shooterDone = true;
                    passed.Add("Shooter practice completed from live assignment/attack/wait observations");
                    Begin(TutorialExercise.Route, routeXml, frame);
                }
                else
                {
                    Require(sample.ProgramKind == PracticeProgramKind.Route && sample.InDefaultState
                        && !sample.Moving && !sample.Turning, "Route completed outside its final idle wait.");
                    routeDone = true;
                    passed.Add("Route practice completed after finite start and final idle wait");
                    Finish("PASS");
                }
            }
            catch (Exception exception) { error = exception.ToString(); Finish("FAIL"); }
        }

        private void Begin(TutorialExercise exercise, string xml, PracticeFrame frame)
        {
            // -1 is intentionally detached from all real editor tabs/documents.
            practice.Begin(exercise, -1, "Diagnostic " + exercise, frame);
            world.GetExistingSystemManaged<DeploymentSystem>().Assign(player, robot, -1, xml);
            phase = exercise == TutorialExercise.Shooter ? "SHOOTER" : "ROUTE";
        }

        private void Finish(string result)
        {
            EditorApplication.update -= Observe;
            listening = false;
            phase = result;
            reader.Dispose();
        }

        private int2 FindCell()
        {
            using var cells = Manager.CreateEntityQuery(typeof(ArenaCell), typeof(CellOwner));
            using var entities = cells.ToEntityArray(Allocator.Temp);
            var free = new HashSet<int2>();
            var owner = player == 0 ? TerritoryOwner.Blue : TerritoryOwner.Red;
            foreach (var entity in entities)
            {
                var tile = Manager.GetComponentData<ArenaCell>(entity);
                if (!tile.Blocked && Manager.GetComponentData<CellOwner>(entity).Value == owner) free.Add(tile.Coordinate);
            }
            using var robots = Manager.CreateEntityQuery(typeof(RobotIdentity), typeof(LocalTransform));
            using var poses = robots.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            foreach (var candidate in free.OrderBy(item => math.lengthsq(CellCoordinates.Center(item))))
            {
                bool clear = true;
                for (int x = -3; x <= 3 && clear; x++)
                    for (int y = -3; y <= 3; y++)
                        if (!free.Contains(candidate + new int2(x, y))) { clear = false; break; }
                foreach (var pose in poses)
                    if (math.distance(pose.Position.xy, CellCoordinates.Center(candidate)) < 5) { clear = false; break; }
                if (clear) return candidate;
            }
            throw new InvalidOperationException("No clear friendly 7x7 patch away from robots; no deployment submitted.");
        }

        private static string Example(string name, PracticeProgramKind expected)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Programming/Examples/" + name + ".xml");
            Require(asset != null, "Missing example " + name);
            Require(BlockProgramCompiler.TryCompile(asset.text, out RobotProgram program, out _)
                && TutorialPracticeProgram.Match(program) == expected, "Example does not match the runtime profile: " + name);
            return asset.text;
        }
    }

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

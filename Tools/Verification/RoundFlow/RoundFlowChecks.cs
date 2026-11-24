using System;
using System.Linq;
using System.Reflection;
using Sprint2.Match;
using Sprint2.Presentation.Robots;
using Sprint2.Presentation.Simulation;
using Sprint2.Programming;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.WorldObjects.Paint;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RoundFlowChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        CheckDocuments();
        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/Simulation.unity");
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/Simulation.unity", OpenSceneMode.Additive);
        try
        {
            using var store = new BlobAssetStore(128);
            using var world = new World("Round flow verification", WorldFlags.Conversion);
            var assembly = typeof(Baker<>).Assembly;
            var settings = Activator.CreateInstance(assembly.GetType("Unity.Entities.BakingSettings", true));
            settings.GetType().GetProperty("BlobAssetStore").SetValue(settings, store);
            assembly.GetType("Unity.Entities.BakingUtility", true).GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { world, scene.GetRootGameObjects(), settings });
            var manager = world.EntityManager;
            using var matchQuery = manager.CreateEntityQuery(typeof(MatchState), typeof(RoundRoster));
            var match = matchQuery.GetSingletonEntity();
            var prefab = manager.GetComponentData<RoundRoster>(match).RobotPrefab;
            Check(manager.HasComponent<Prefab>(prefab) && manager.HasComponent<ProgramExecutor>(prefab), "Robot prefab not baked.");
            using var robots = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(RobotHome));
            using var executors = manager.CreateEntityQuery(typeof(ProgramExecutor), typeof(ProgramExecution));
            Check(robots.CalculateEntityCount() == 4, "Expected two starting robots per player.");
            var clockSystem = world.GetOrCreateSystemManaged<RoundClockSystem>();
            var scoreSystem = world.GetOrCreateSystemManaged<RoundScoreSystem>();
            var nextSystem = world.GetOrCreateSystemManaged<NextRoundSystem>();
            for (int round = 1; round <= 3; round++)
            {
                using (var bodies = robots.ToEntityArray(Allocator.Temp))
                foreach (var robot in bodies)
                {
                    manager.SetComponentData(robot, LocalTransform.FromPosition(new float3(5, 5, 0)));
                    manager.SetComponentData(robot, new PhysicsVelocity { Linear = new float3(1, 2, 0) });
                }
                var state = manager.GetComponentData<MatchState>(match);
                state.Running = true;
                state.PlayerOneReady = state.PlayerTwoReady = true;
                state.SurrenderRequested = round == 2;
                manager.SetComponentData(match, state);
                var clock = manager.GetComponentData<RoundClock>(match);
                clock.Elapsed = round == 2 ? 1 : clock.Duration;
                manager.SetComponentData(match, clock);
                clockSystem.Update();
                Check(manager.GetComponentData<MatchState>(match).Finished, "Round did not finish.");
                scoreSystem.Update();
                if (round != 2)
                {
                    nextSystem.Update();
                    Check(manager.GetComponentData<MatchState>(match).RoundNumber == round, "Results were skipped.");
                    state = manager.GetComponentData<MatchState>(match);
                    state.NextRoundRequested = true;
                    manager.SetComponentData(match, state);
                }
                nextSystem.Update();
                state = manager.GetComponentData<MatchState>(match);
                Check(state.RoundNumber == round + 1 && state.RobotsPerPlayer == round + 2, "Wrong round or roster count.");
                Check(!state.Running && !state.Finished && !state.PlayerOneReady && state.PlayerTwoReady,
                    "Readiness was not reset for solo mode.");
                Check(robots.CalculateEntityCount() == (round + 2) * 2 && executors.CalculateEntityCount() == (round + 2) * 2,
                    "Expected one new robot and executor per player.");
                Check(!manager.GetComponentData<RoundResult>(match).Counted, "Score result was not reset.");
                Check(manager.GetComponentData<RoundClock>(match).Remaining == clock.Duration, "Timer not reset.");
                using (var bodies = robots.ToEntityArray(Allocator.Temp))
                foreach (var robot in bodies)
                {
                    Check(math.all(manager.GetComponentData<LocalTransform>(robot).Position == manager.GetComponentData<RobotHome>(robot).Pose.Position),
                        "Robot not returned home.");
                    Check(math.lengthsq(manager.GetComponentData<PhysicsVelocity>(robot).Linear) == 0, "Velocity not reset.");
                }
                using var runners = executors.ToEntityArray(Allocator.Temp);
                Check(runners.Select(e => manager.GetComponentObject<ProgramExecution>(e)).Distinct().Count() == runners.Length,
                    "Robots share mutable execution state.");
                nextSystem.Update();
                Check(robots.CalculateEntityCount() == (round + 2) * 2, "Round advanced twice.");
            }
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        var shell = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        Check(shell.GetComponent<MatchControlsView>().SurrenderButton != null, "Surrender button missing.");
        var editor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingEditor.prefab").GetComponent<NativeProgrammingEditor>();
        Check(editor.UnitButtonPrefab != null, "Program tab prefab missing.");
        Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Arena/Assets/PlayerBases.prefab").GetComponent<RoundRobotViews>().RobotPrefab != null,
            "Roster visual prefab missing.");
        return "Passed: starter states; independent saved programs; full Simulation baking; timer end; surrender before timeout; three round transitions; one new robot per team per round; home poses; timer/readiness/result reset; independent execution; no duplicate spawns; UI prefab references. No Play Mode.";
    }

    private static void CheckDocuments()
    {
        var type = typeof(NativeProgrammingEditor).Assembly.GetType("Sprint2.Programming.BlockProgramSave", true);
        string xml = (string)type.GetField("Empty").GetRawConstantValue();
        Check(BlockProgramCompiler.TryCompile(xml, out var program, out _), "Starter program invalid.");
        Check(program.States.Count == 2 && program.InitialState.Name == "start" && program.DefaultState.Name == "update", "Wrong starter states.");
        var save = Activator.CreateInstance(type);
        var field = type.GetField("programs");
        var original = (string[])field.GetValue(save);
        string previous = xml.Replace(">start<", ">custom<");
        original[0] = previous;
        type.GetMethod("EnsureCount", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(save, new object[] { 5 });
        var documents = (string[])field.GetValue(save);
        Check(documents.Length == 5 && documents[0] == previous && documents.Skip(1).All(d => d == xml),
            "Adding robot lost previous program or copied another robot's program.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

using System;
using System.Collections.Generic;
using Sprint2.Arena.Cells;
using Sprint2.Composition;
using Sprint2.Match;
using Sprint2.Programming;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

public static class SimulationChecks
{
    public static string[] Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        var results = new List<string>();
        Profiles();
        results.Add("Timed, distance, short and zero-length motion profiles preserve their limits and smoothly start/stop.");
        ValidateDocuments();
        results.Add("A document warning remains until corrected, including an error in the second robot program.");
        Executors();
        results.Add("Separate executors target their own robots, wait for completion, handle turns/repeats/state changes and yield bounded work.");
        results.Add(CheckAutomaticStart());
        SavedResources();
        results.Add("Saved Main links the simulation subscene; four bodies, four executors, two own-program tabs and persistent warning controls are present.");
        return results.ToArray();
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void Profiles()
    {
        var motion = new RobotMotion { Speed = 4, AccelerationTime = 0.2f, BrakingTime = 0.2f };
        foreach (float amount in new[] { 0f, 0.001f, 0.1f, 0.8f, 5f })
        {
            var state = new ActionProgress();
            SpeedProfile.Configure(ref state, motion, amount, false);
            Check(math.abs(SpeedProfile.Distance(state, state.Duration) - amount) < 0.0001f, "Distance profile overshot or undershot.");
            float previous = 0;
            float total = 0;
            for (int tick = 0; tick < 1000; tick++)
            {
                float next = SpeedProfile.Distance(state, (tick + 1) / 60f);
                Check(next + 0.00001f >= previous, "Profile reversed.");
                total += next - previous;
                previous = next;
            }
            Check(math.abs(total - amount) < 0.0001f, "Tick integration changed distance.");

            SpeedProfile.Configure(ref state, motion, amount, true);
            Check(math.abs(state.Duration - amount) < 0.00001f, "Acceleration or braking extends timed command.");
            Check(math.isfinite(SpeedProfile.Distance(state, 100)), "Zero/short command produced NaN.");
        }
        var full = new ActionProgress();
        SpeedProfile.Configure(ref full, motion, 2, true);
        Check(SpeedProfile.Distance(full, 0.01f) / 0.01f < 0.05f, "Acceleration does not start smoothly.");
        Check((SpeedProfile.Distance(full, 2) - SpeedProfile.Distance(full, 1.99f)) / 0.01f < 0.05f, "Braking does not finish smoothly.");
    }

    private const string Empty = "<xml><block type=\"unit_state\"><field name=\"NAME\">Main</field><field name=\"INITIAL\">TRUE</field><field name=\"DEFAULT\">TRUE</field></block></xml>";

    private static void ValidateDocuments()
    {
        var validation = new ProgramValidation();
        validation.Update(new[] { Empty, "<xml/>" }, 2);
        string warning = validation.Warning(0);
        Check(warning != null && warning.Contains("2"), "Second document error is hidden.");
        validation.Update(new[] { Empty, "<xml/>" }, 2);
        Check(validation.Warning(0) == warning, "Unchanged error disappeared.");
        validation.Update(new[] { Empty, Empty }, 2);
        Check(validation.Warning(0) == null, "Corrected warning did not clear.");
    }

    private static SequenceCommand Sequence(params Command[] commands) => new SequenceCommand("sequence", new List<Command>(commands));

    private static RobotProgram Program(SequenceCommand body)
    {
        return new RobotProgram(new Dictionary<string, ProgramState> { ["Main"] = new ProgramState("main", "Main", body) }, "Main", "Main");
    }

    private static Entity Executor(EntityManager manager, Entity robot, RobotProgram program)
    {
        var entity = manager.CreateEntity(typeof(ProgramExecutor), typeof(MoveIntent), typeof(TurnIntent), typeof(NavigateIntent), typeof(ActionProgress));
        manager.SetComponentData(entity, new ProgramExecutor { Robot = robot });
        manager.SetComponentEnabled<MoveIntent>(entity, false);
        manager.SetComponentEnabled<TurnIntent>(entity, false);
        manager.SetComponentEnabled<NavigateIntent>(entity, false);
        manager.AddComponentObject(entity, new RobotRoute());
        var execution = new ProgramExecution();
        execution.SetProgram(program);
        manager.AddComponentObject(entity, execution);
        return entity;
    }

    private static void Executors()
    {
        using var world = new World("Edit-mode executor checks");
        world.SetTime(new TimeData(0, 1f / 60));
        var manager = world.EntityManager;
        Entity robot = manager.CreateEntity(typeof(LocalTransform), typeof(RobotMotion), typeof(PhysicsVelocity));
        manager.SetComponentData(robot, LocalTransform.Identity);
        manager.SetComponentData(robot, new RobotMotion { Speed = 4, AccelerationTime = 0.2f, BrakingTime = 0.2f, TurnSpeed = math.PI });
        Entity executor = Executor(manager, robot, Program(Sequence(new MoveCommand("move", MoveLimit.Seconds, 1), new TurnCommand("turn", 90))));
        Entity idle = Executor(manager, robot, null);
        var system = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        system.Update();
        Check(executor != robot && manager.IsComponentEnabled<MoveIntent>(executor), "Intent not emitted from a separate executor.");
        Check(!manager.HasComponent<MoveIntent>(robot), "Robot owns an interpreter request.");
        Check(!manager.IsComponentEnabled<MoveIntent>(idle), "Empty opponent executed code.");
        system.Update();
        Check(!manager.IsComponentEnabled<TurnIntent>(executor), "Executor did not wait for movement.");

        manager.SetComponentData(executor, new ActionProgress { Status = ActionStatus.Completed });
        world.GetOrCreateSystemManaged<ProgramActionCompletionSystem>().Update();
        system.Update();
        Check(manager.IsComponentEnabled<TurnIntent>(executor) && !manager.IsComponentEnabled<MoveIntent>(executor), "Completion did not advance to the turn.");
        world.GetOrCreateSystemManaged<TurnIntentSystem>().Update();
        Check(manager.GetComponentData<PhysicsVelocity>(robot).Angular.z < 0, "Positive angle must turn right.");

        var execution = manager.GetComponentObject<ProgramExecution>(executor);
        manager.SetComponentEnabled<TurnIntent>(executor, false);
        var zero = new ArithmeticExpression("division", ArithmeticOperator.Divide,
            new LiteralExpression<int>("one", 1), new LiteralExpression<int>("zero", 0));
        execution.SetProgram(Program(Sequence(new IfCommand("if", new ComparisonExpression("compare", ComparisonOperator.Equal,
            zero, new LiteralExpression<int>("value", 0)), Sequence(), Sequence()))));
        system.Update();
        Check(execution.Warning == "Деление на ноль." && execution.SourceBlockId == "division", "Runtime expression warning lost its block.");

        execution.SetProgram(Program(Sequence(new ChangeStateCommand("loop", "Main"))));
        system.Update();
        Check(execution.Frames.Count == 1 && !execution.Waiting, "Instant state loop was not bounded.");
        execution.SetProgram(Program(Sequence(new RepeatCommand("repeat", 2, Sequence(new TurnCommand("turn", -90))))));
        system.Update();
        for (int repetition = 0; repetition < 2; repetition++)
        {
            Check(manager.IsComponentEnabled<TurnIntent>(executor), "Repeat lost a turn.");
            manager.SetComponentData(executor, new ActionProgress { Status = ActionStatus.Completed });
            world.GetOrCreateSystemManaged<ProgramActionCompletionSystem>().Update();
            system.Update();
        }
        Check(!execution.Waiting, "Repeat failed to finish its state.");
    }

    public static string CheckAutomaticStart()
    {
        using var world = new World("Edit-mode round start checks");
        var manager = world.EntityManager;
        Entity entity = manager.CreateEntity(typeof(MatchState), typeof(RoundRoster), typeof(RoundClock), typeof(RoundResult));
        manager.AddBuffer<PlayerDeployment>(entity);
        manager.AddBuffer<ScoredCell>(entity);
        manager.SetComponentData(entity, new MatchState { RoundNumber = 1 });
        var system = world.GetOrCreateSystemManaged<RoundStartSystem>();
        var firstBase = manager.CreateEntity(typeof(StartingTerritory));
        var secondBase = manager.CreateEntity(typeof(StartingTerritory));
        manager.SetComponentData(firstBase, new StartingTerritory { Seeded = true });
        system.Update();
        Check(!manager.GetComponentData<MatchState>(entity).Running, "Round started before both bases were seeded.");
        manager.SetComponentData(secondBase, new StartingTerritory { Seeded = true });
        system.Update();
        Check(manager.GetComponentData<MatchState>(entity).Running, "Round did not start automatically.");

        manager.SetComponentData(entity, new MatchState { Finished = true, RoundNumber = 1 });
        system.Update();
        Check(!manager.GetComponentData<MatchState>(entity).Running, "Finished round restarted.");

        manager.SetComponentData(entity, new MatchState { Finished = true, RoundNumber = 1, NextRoundRequested = true });
        manager.SetComponentData(entity, new RoundResult { Counted = true });
        world.GetOrCreateSystemManaged<NextRoundSystem>().Update();
        system.Update();
        var nextRound = manager.GetComponentData<MatchState>(entity);
        Check(nextRound.RoundNumber == 2 && nextRound.Running, "Next round did not start automatically.");

        var shell = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        var controls = shell.GetComponent<Sprint2.Presentation.Simulation.MatchControlsView>();
        Check(shell.transform.Find("Header/MatchControls/Ready") == null, "Ready button was saved in the shell.");
        Check(shell.transform.Find("Header/MatchControls/Surrender") == null, "Surrender button was saved in the shell.");
        Check(controls != null && controls.Status != null && controls.Timer != null,
            "Match controls are missing references.");
        return "First and subsequent rounds start automatically after both bases are seeded. Finished rounds stay finished. The shell has status and timer controls and no Ready or Surrender buttons.";
    }

    private static void SavedResources()
    {
        var shell = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        var controls = shell.GetComponent<Sprint2.Presentation.Simulation.MatchControlsView>();
        Check(controls != null && controls.WarningText != null && controls.EditorInput != null, "Shell controls are not saved.");
        Check(controls.Editor.UnitButtons.Length == 2, "Editor includes opponent or unused program tabs.");
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Sprint2.Editor.SimulationSceneSetup.ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
        try
        {
            var bodies = new List<RobotBodyAuthoring>();
            var executors = new List<ProgramExecutorAuthoring>();
            int matches = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                bodies.AddRange(root.GetComponentsInChildren<RobotBodyAuthoring>());
                executors.AddRange(root.GetComponentsInChildren<ProgramExecutorAuthoring>());
                matches += root.GetComponentsInChildren<MatchAuthoring>().Length;
                foreach (var component in root.GetComponentsInChildren<UnityEngine.Component>(true))
                    Check(component != null, "Saved subscene has a missing script.");
            }
            Check(bodies.Count == 4 && executors.Count == 4 && matches == 1, "Saved simulation composition is wrong.");
            foreach (var executor in executors)
                Check(executor.Robot != null && executor.Robot.gameObject != executor.gameObject
                    && executor.Player == executor.Robot.Player && executor.ProgramSlot == executor.Robot.Slot,
                    "Executor-to-robot link was not saved.");
        }
        finally { UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); }
    }
}

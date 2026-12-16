using System;
using System.Linq;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Presentation.Robots;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Walls;
using Sprint2.WorldObjects.Selection;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RobotDeploymentChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        CheckPaint();
        CheckBlocks();
        CheckDeployment();
        CheckRoster(false);
        CheckRoster(true);

        var settings = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Match/Prefabs/MatchState.prefab")
            .GetComponent<MatchAuthoring>();
        var prefabs = new[] { settings.RoundRobotPrefab, settings.Turtle, settings.Healer, settings.Ram, settings.Push };
        for (int i = 0; i < prefabs.Length; i++)
        {
            var robot = prefabs[i].GetComponent<RobotBodyAuthoring>();
            var kind = (RobotKind)i;
            var profile = new[] { "Shooter", "Turtle", "Healer", "Ram", "Pusher" }[i];
            var expectedProfile = $"Assets/Game/Balance/Robots/Profiles/{profile}.json";
            Check(robot.Kind == kind && AssetDatabase.GetAssetPath(robot.Config) == expectedProfile,
                $"Invalid prefab or balance profile for {kind}.");
        }
        float shooterRadius = prefabs[0].GetComponent<UnityEngine.SphereCollider>().radius;
        Check(Mathf.Approximately(prefabs[1].GetComponent<UnityEngine.SphereCollider>().radius, shooterRadius * 1.5f),
            "The Turtle should be 1.5 times the size of the Shooter.");
        var view = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Match/Prefabs/RoundRobotView.prefab")
            .GetComponent<RobotEntityView>();
        Check(view.Gear != null && view.GearByKind.Skip(1).Count(sprite => sprite != null) == 4,
            "Expected four distinct equipment sprites on the robot view.");

        CheckScene("Simulation", objects =>
            Check(!objects.SelectMany(root => root.GetComponentsInChildren<RobotBodyAuthoring>(true)).Any(),
                "Simulation starts with preplaced robots."));
        CheckScene("WorldObjects", objects =>
        {
            var bases = objects.SelectMany(root => root.GetComponentsInChildren<WorldObjectAuthoring>(true))
                .Where(item => item.Building == BuildingKind.Base).ToArray();
            Check(bases.Length == 2 && bases.Any(item => item.Color == AffiliationColor.Blue) &&
                bases.Any(item => item.Color == AffiliationColor.Red), "Expected one base per side.");
        });

        return "PASS: robot placement and orientation, robot prefabs, two team bases, empty robot field, new blocks, figure charge and base victory.";
    }

    private static void CheckRoster(bool tutorial)
    {
        using var world = new World("Saved roster selection");
        var em = world.EntityManager;
        var match = em.CreateEntity(typeof(MatchState), typeof(RoundRoster));
        em.SetComponentData(match, new MatchState { ScoreIntervalSeconds = 8 });
        var normal = em.CreateEntity(typeof(Prefab));
        var legacy = em.CreateEntity(typeof(Prefab));
        em.SetComponentData(match, new RoundRoster { RobotPrefab = normal });
        em.AddBuffer<RobotRosterEntry>(match).Add(new RobotRosterEntry { Prefab = normal, TutorialPrefab = legacy });
        for (int i = 0; i < 2; i++)
            em.AddComponentData(em.CreateEntity(), new StartingTerritory { Seeded = true });

        var active = typeof(Sprint2.Training.TrainingSession).GetProperty("Active");
        var original = active.GetValue(null);
        try
        {
            active.SetValue(null, tutorial);
            world.GetOrCreateSystemManaged<RoundStartSystem>().Update();
            var state = em.GetComponentData<MatchState>(match);
            var expected = tutorial ? legacy : normal;
            Check(state.Running && state.ScoreIntervalSeconds == (tutorial ? 0 : 8) &&
                em.GetBuffer<RobotRosterEntry>(match)[0].Prefab == expected &&
                em.GetComponentData<RoundRoster>(match).RobotPrefab == expected, "Incorrect round roster");
        }
        finally { active.SetValue(null, original); }
    }

    private static void CheckDeployment()
    {
        using var world = new World("Robot deployment verification");
        var manager = world.EntityManager;
        var system = world.GetOrCreateSystemManaged<DeploymentSystem>();
        var match = manager.CreateEntity(typeof(MatchState), typeof(RoundRoster));
        manager.SetComponentData(match, new MatchState { Running = true });
        manager.SetComponentData(match, new RoundRoster { MaxElixir = 10 });
        var prefab = manager.CreateEntity(typeof(Prefab), typeof(RobotIdentity), typeof(RobotHome),
            typeof(LocalTransform), typeof(ColorAffiliation), typeof(ObjectReferenceId), typeof(ProgramExecutor),
            typeof(ActionProgress), typeof(PhysicsVelocity), typeof(MoveIntent), typeof(TurnIntent), typeof(NavigateIntent));
        manager.AddComponentObject(prefab, new ProgramExecution());
        manager.AddComponentObject(prefab, new RobotRoute());
        manager.SetComponentData(prefab, LocalTransform.Identity);
        manager.AddBuffer<RobotRosterEntry>(match).Add(new RobotRosterEntry { Prefab = prefab, Cost = 3 });
        var deployment = manager.AddBuffer<PlayerDeployment>(match);
        deployment.Add(new PlayerDeployment { Elixir = 5 });
        deployment.Add(new PlayerDeployment { Elixir = 5 });

        Entity PaintCell(int x, int y)
        {
            var cell = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
            manager.SetComponentData(cell, new ArenaCell { Coordinate = new int2(x, y) });
            manager.SetComponentData(cell, new CellOwner { Value = TerritoryOwner.Blue });
            return cell;
        }

        PaintCell(0, 0);
        using var robots = manager.CreateEntityQuery(typeof(RobotIdentity));
        system.Deploy(1, 0, int2.zero);
        system.Update();
        Check(robots.IsEmpty && manager.GetBuffer<PlayerDeployment>(match)[1].Elixir == 5,
            "Enemy placement must leave the field and elixir untouched.");

        system.Deploy(0, 0, int2.zero);
        system.Update();
        Check(robots.IsEmpty && manager.GetBuffer<PlayerDeployment>(match)[0].Elixir == 5,
            "Painting only the center must not allow placement.");

        for (int y = -2; y <= 2; y++)
        for (int x = -1; x <= 4; x++)
            if (x != 0 || y != 0) PaintCell(x, y);

        system.Deploy(0, 0, int2.zero, clockwiseDegrees: 30f);
        system.Update();
        Check(robots.CalculateEntityCount() == 1 && manager.GetBuffer<PlayerDeployment>(match)[0].Elixir == 2,
            "Friendly placement must spawn a robot and spend elixir.");
        using var placed = robots.ToEntityArray(Allocator.Temp);
        var robot = placed[0];
        var pose = manager.GetComponentData<LocalTransform>(robot);
        var home = manager.GetComponentData<RobotHome>(robot).Pose;
        var forward = new float3(0, -1, 0);
        var expected = new float3(-0.5f, -math.sqrt(0.75f), 0);
        Check(math.distancesq(math.rotate(pose.Rotation, forward), expected) < 0.000001f &&
            math.distancesq(math.rotate(home.Rotation, forward), expected) < 0.000001f,
            "Deployment must preserve the selected clockwise angle in both the robot pose and its home pose.");

        var large = manager.Instantiate(prefab);
        manager.AddComponent<Prefab>(large);
        manager.AddComponentData(large, new RobotMotion { Radius = 1.65f });
        manager.GetBuffer<RobotRosterEntry>(match).Add(new RobotRosterEntry { Prefab = large, Cost = 1 });
        system.Deploy(0, 1, new int2(2, 0));
        system.Update();
        Check(robots.CalculateEntityCount() == 1 && manager.GetBuffer<PlayerDeployment>(match)[0].Elixir == 2,
            "Turtle overlaps a smaller robot or spends elixir on a failed placement");

        var execution = manager.GetComponentObject<ProgramExecution>(robot);
        Check(execution.Program == null, "New robots must wait for a program.");

        const string program = "<xml><block type='unit_state' id='s'><field name='NAME'>start</field>" +
            "<field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field></block></xml>";
        system.Assign(1, robot, 0, program);
        system.Update();
        Check(execution.Program == null, "Assignment to an enemy robot was accepted.");
        system.Assign(0, robot, 0, program);
        system.Update();
        var first = execution.Program;
        Check(first != null && execution.CurrentState == "start", "Deployment did not apply the program snapshot.");
        system.Assign(0, robot, 0, program.Replace(">start<", ">next<"));
        system.Update();
        Check(first != execution.Program && execution.CurrentState == "next", "New snapshot did not replace the program.");
    }

    private static void CheckPaint()
    {
        var paint = new WallPaint { Capacity = 10, Blue = 5 };
        Check(paint.Add(AffiliationColor.Red, 3) == AffiliationColor.Blue && paint.Blue == 2 && paint.Red == 0,
            "Enemy paint should drain the current color.");
        Check(paint.Add(AffiliationColor.Red, 2) == AffiliationColor.Neutral, "Zero paint must be gray.");
        Check(paint.Add(AffiliationColor.Red, 12) == AffiliationColor.Red && paint.Red == 10,
            "Paint must refill in the new color and respect capacity.");
        paint.Add(AffiliationColor.Blue, 11);
        Check(paint.Blue == 1 && paint.Red == 0, "Paint strength remaining after neutralization was lost.");
        Check(new RoundResult { BlueCells = 50, BlueBaseDestroyed = true }.Winner < 0,
            "Base destruction must override territory score.");
    }

    private static void CheckBlocks()
    {
        const string state = "<xml><block type='unit_state' id='s'><field name='NAME'>start</field>" +
            "<field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field><next>{0}</next></block></xml>";
        foreach (string type in new[] { "unit_move_forward", "unit_move_until_collision", "unit_shoot" })
        {
            string action = $"<block type='{type}' id='a'><field name='DISTANCE'>3</field></block>";
            Check(BlockProgramCompiler.TryCompile(string.Format(state, action), out _, out var error),
                $"Cannot compile {type}: {error?.Message}");
        }
    }

    private static void CheckScene(string name, Action<GameObject[]> assertion)
    {
        string path = $"Assets/Game/Scenes/{name}.unity";
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try { assertion(scene.GetRootGameObjects()); }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

using System;
using System.Collections;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Balance;
using Sprint2.Composition;
using Sprint2.Match;
using Sprint2.Presentation.Audio;
using Sprint2.Presentation.Simulation;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.WorldObjects.Combat;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class Fixes11Checks
{
    static void Check(bool ok, string description)
    {
        if (!ok) throw new Exception(description);
    }

    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only");
        var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        var sound = root.GetComponent<MatchSounds>();
        Check(sound.Music && sound.Music != sound.GetComponent<AudioSource>() && sound.Music.loop &&
            sound.Codingtime && sound.Fight && sound.Countdown && root.GetComponent<MatchControlsView>().CodingFont &&
            sound.BattleLoop && sound.CodingLoop && sound.BattleLoop != sound.CodingLoop &&
            sound.BattleLoop.length > 0 && sound.CodingLoop.length >= 60, "Music, cue and font references");
        var hud = root.GetComponent<MatchControlsView>().HudMaterial;
        Check(hud && hud.passCount == 2 && !ShaderUtil.ShaderHasError(hud.shader), "HUD shader");
        var turtle = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Match/Prefabs/Turtle.prefab");
        Check(turtle.GetComponent<UnityEngine.SphereCollider>().radius <= 1.12f, "Turtle clearance");
        Timing();
        Death();
        Navigation();
        return "PASS: audio, HUD, Turtle, frozen clock, phase transitions, planar motion, death position, duplicate pulses and reserved navigation";
    }

    static void Timing()
    {
        var config = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Balance/Match/Round.json");
        var settings = JsonUtility.FromJson<RoundBalance>(config.text);
        Check(settings.CodingTimes.Length == 3 && settings.CodingTimes[0].Seconds == 60, "Round config");
        using var world = new World("Clock", WorldFlags.Editor);
        var em = world.EntityManager;
        var group = world.GetOrCreateSystemManaged<RobotSimulationGroup>();
        group.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RoundClockSystem>());
        var match = em.CreateEntity(typeof(MatchState), typeof(RoundClock));
        em.SetComponentData(match, new MatchState { Running = true });
        em.SetComponentData(match, new RoundClock { Duration = 600, Elapsed = 120 });
        var schedule = em.AddBuffer<CodingWindow>(match);
        foreach (var window in settings.CodingTimes) schedule.Add(window);
        for (int i = 0; i < 65; i++)
        {
            world.SetTime(new TimeData(120+i,1));
            group.Update();
            var clock = em.GetComponentData<RoundClock>(match);
            if (i < 64) Check(clock.Elapsed == 120 && clock.Coding.Active, "Freeze " + i);
            if (i >= 59 && i < 63) Check(clock.Coding.Count == 62-i, "Countdown " + i);
            if (i == 64) Check(!clock.Coding.Active && clock.Elapsed == 121, "Resume");
        }
        Check(world.Time.ElapsedTime == 184, "World time leaked");
        var motion = world.GetOrCreateSystemManaged<RobotPlanarMotionSystem>();
        var body = em.CreateEntity(typeof(LocalTransform),typeof(PhysicsVelocity),typeof(RobotMotion));
        em.SetComponentData(body, new RobotMotion { Radius = 1.1f });
        em.SetComponentData(body, LocalTransform.FromPosition(new float3(2,3,7)));
        em.SetComponentData(body, new PhysicsVelocity { Linear = new float3(1000,0,20) });
        world.SetTime(new TimeData(185,1f/60));
        motion.Update();
        var velocity = em.GetComponentData<PhysicsVelocity>(body).Linear;
        Check(velocity.z == 0 && velocity.x > 0 && velocity.x < 60 && em.GetComponentData<LocalTransform>(body).Position.z == 0, "Planar physics");
    }

    static Entity Robot(EntityManager em, RuleBook book, RuleProgram program, float2 position)
    {
        var e = em.CreateEntity(typeof(RobotIdentity), typeof(ProgramExecutor), typeof(LocalTransform),
            typeof(NavigateIntent), typeof(ActionProgress), typeof(RobotMotion), typeof(PhysicsVelocity));
        em.SetComponentData(e, new RobotMotion { Radius = 1.1f });
        em.SetComponentData(e, LocalTransform.FromPosition(new float3(position, 0)));
        em.SetComponentData(e, new ProgramExecutor { Robot = e });
        em.SetComponentEnabled<NavigateIntent>(e, false);
        var execution = new ProgramExecution();
        execution.SetProgram(RuleCompiler.Compile(program, book));
        em.AddComponentObject(e, execution);
        return e;
    }

    static void Death()
    {
        using var world = new World("Death", WorldFlags.Editor);
        var em = world.EntityManager;
        var runner = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        var health = world.GetOrCreateSystemManaged<CombatHealthSystem>();
        var match = em.CreateEntity(typeof(MatchState));
        em.SetComponentData(match, new MatchState { Running = true, RoundNumber = 1 });
        var book = new RuleBook();
        var death = book.Add();
        var row = new RuleLine { Test = new RuleBlock(BlockKind.Died) { Target = RuleTarget.Self } };
        death.Lines.Add(row);
        row.Actions.Add(new RuleBlock(BlockKind.Move) { Target = RuleTarget.Enemy });
        Check(death.Error(book) != null, "Death must reject movement");
        row.Actions.Clear();
        for (int i = 0; i < 4; i++)
            row.Actions.Add(new RuleBlock(BlockKind.SendSignal) { Target = RuleTarget.SelfPosition });
        var listen = book.Add();
        listen.Lines.Add(new RuleLine
        {
            Test = new RuleBlock(BlockKind.Signal),
            Actions = { new RuleBlock(BlockKind.Move) { Target = RuleTarget.Signal } }
        });
        var receiver = Robot(em,book,listen,default);
        var at = new float2(14,8);
        var sender = Robot(em,book,death,at);
        em.AddComponentData(sender,new ColorAffiliation { Color = AffiliationColor.Blue });
        em.AddComponentData(sender,new CombatHealth());
        runner.Update();
        Check(!em.IsComponentEnabled<NavigateIntent>(receiver), "Early death");
        health.Update();
        Check(!em.Exists(sender), "Death not applied");
        runner.Update();
        Check(em.IsComponentEnabled<NavigateIntent>(receiver) &&
            math.all(em.GetComponentData<NavigateIntent>(receiver).Point == at), "Wrong death coordinates");
        var execution = em.GetComponentObject<ProgramExecution>(receiver);
        var events = (IDictionary)typeof(ProgramExecution).GetField("SignalEvents",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(execution);
        Check(!events.Contains(SignalColor.Red), "Duplicate signal waiting");
    }

    static void Navigation()
    {
        var data = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/Game/Robots/Navigation/Assets/ArenaNavigation.asset");
        var mesh = NavMesh.AddNavMeshData(data);
        try
        {
            using var world = new World("Reservation",WorldFlags.Editor);
            var em = world.EntityManager;
            world.GetOrCreateSystemManaged<DeploymentSystem>();
            var runner = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
            var book = new RuleBook();
            var mark = book.Place(new Vector2(0,0));
            var program = book.Add();
            program.Lines.Add(new RuleLine
            {
                Test = new RuleBlock(BlockKind.Always),
                Actions = { new RuleBlock(BlockKind.Move) { Target = RuleTarget.Point, Point = mark.Id, FreeNearby = true, Amount = 8 } }
            });
            float2 Start(float x)
            {
                Check(NavMesh.SamplePosition(new Vector3(x,0,0),out var hit,5,NavMesh.AllAreas), "Navigation origin");
                return new float2(hit.position.x,hit.position.z);
            }
            var pa = Start(11);
            var pb = Start(14);
            var a = Robot(em,book,program,pa);
            var b = Robot(em,book,program,pb);
            var c = Robot(em,book,program,new float2(-8,0));
            runner.Update();
            Check(!em.IsComponentEnabled<NavigateIntent>(c), "Already in range");
            var x = em.GetComponentData<NavigateIntent>(a);
            var y = em.GetComponentData<NavigateIntent>(b);
            Check(x.Reserved && y.Reserved && math.distance(x.Point,y.Point) >= 2.2f &&
                math.abs(math.length(x.Point)-8) <= .06f, "Nearby reservations " + pa + " / " + pb + " => " + x.Point + " / " + y.Point);
        }
        finally { if (mesh.valid) mesh.Remove(); }
    }
}

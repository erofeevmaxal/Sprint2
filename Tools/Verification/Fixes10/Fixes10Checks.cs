using System;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Selection;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;

public static class Fixes10Checks
{
    static void Check(bool ok, string error)
    {
        if (!ok) throw new Exception(error);
    }

    public static string Run()
    {
        CheckCards();
        CheckShots();
        CheckPush(typeof(ArenaSurface), false, true);
        CheckPush(typeof(ArenaDivider), false, true);
        CheckPush(typeof(PivotGate), false, true);
        CheckPush(typeof(RobotIdentity), false, false);
        CheckPush(typeof(ArenaSurface), true, false);
        CheckPush(typeof(ArenaDivider), true, false);
        CheckPush(typeof(PivotGate), true, false);
        return "PASS: saved card programs, two deployments, paint modes, pinned blocks, delayed contact, robots";
    }

    static RuleProgram MakeProgram(RuleBook book)
    {
        var program = book.Add();
        program.Lines.Add(new RuleLine
        {
            Test = new RuleBlock(BlockKind.Always),
            Actions = { new RuleBlock(BlockKind.Shoot), new RuleBlock(BlockKind.Wait) }
        });
        return program;
    }

    static void CheckCards()
    {
        var book = new RuleBook();
        book.Add();
        MakeProgram(book);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        object Call(string method, params object[] args) =>
            typeof(RuleBook).GetMethod(method, flags).Invoke(book, args);
        Call("SetCardProgram", 0, 1);
        Call("SetCardProgram", 4, 0);
        book = JsonUtility.FromJson<RuleBook>(JsonUtility.ToJson(book));
        Check((int)Call("CardProgram", 0) == 1 && (int)Call("CardProgram", 1) == -1, "Saved card");
        Call("RemoveProgram", 0);
        Check((int)Call("CardProgram", 0) == 0 && (int)Call("CardProgram", 4) == -1, "Deleted tab");

        using var world = new World("Card deployment");
        var em = world.EntityManager;
        var system = world.GetOrCreateSystemManaged<DeploymentSystem>();
        var match = em.CreateEntity(typeof(MatchState), typeof(RoundRoster));
        em.SetComponentData(match, new MatchState { Running = true });
        em.SetComponentData(match, new RoundRoster { MaxElixir = 10 });
        var prefab = em.CreateEntity(typeof(Prefab), typeof(RobotIdentity), typeof(RobotHome),
            typeof(LocalTransform), typeof(ColorAffiliation), typeof(ObjectReferenceId), typeof(ProgramExecutor),
            typeof(ActionProgress), typeof(PhysicsVelocity), typeof(MoveIntent), typeof(TurnIntent), typeof(NavigateIntent));
        em.AddComponentObject(prefab, new ProgramExecution());
        em.AddComponentObject(prefab, new RobotRoute());
        em.SetComponentData(prefab, LocalTransform.Identity);
        em.AddBuffer<RobotRosterEntry>(match).Add(new RobotRosterEntry { Prefab = prefab, Cost = 1 });
        em.AddBuffer<PlayerDeployment>(match).Add(new PlayerDeployment { Elixir = 5 });
        for (int x = -1; x <= 5; x++)
        for (int y = -1; y <= 1; y++)
        {
            var cell = em.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
            em.SetComponentData(cell, new ArenaCell { Coordinate = new int2(x, y) });
            em.SetComponentData(cell, new CellOwner { Value = TerritoryOwner.Blue });
        }

        int slot = (int)Call("CardProgram", 0);
        var snapshot = RuleCompiler.Compile(book.Programs[slot], book);
        system.Deploy(0, 0, new int2(0, 0), 0, slot, snapshot);
        system.Deploy(0, 0, new int2(4, 0), 0, slot, snapshot);
        system.Update();
        using var query = em.CreateEntityQuery(typeof(ProgramExecutor));
        using var robots = query.ToEntityArray(Allocator.Temp);
        Check(robots.Length == 2, "Two deployments");
        foreach (var robot in robots)
            Check(em.GetComponentData<ProgramExecutor>(robot).ProgramSlot == slot &&
                em.GetComponentObject<ProgramExecution>(robot).Program == snapshot, "Missing program on spawn");
    }

    static void CheckShots()
    {
        var saved = new RuleBook();
        MakeProgram(saved).Lines[0].Test = new RuleBlock(BlockKind.Paint) { Paint = PaintTest.AboveHalf };
        string json = JsonUtility.ToJson(saved).Replace("\"Paint\":", "\"Stamina\":");
        var parse = typeof(RuleEditor).GetMethod("ParseBook", BindingFlags.Static | BindingFlags.NonPublic);
        var old = ((RuleBook)parse.Invoke(null, new object[] { json, false })).Programs[0].Lines[0].Test;
        Check(old.Kind == BlockKind.Paint && old.Paint == PaintTest.AboveHalf, "Draft migration");
        using var world = new World("Paint modes");
        var em = world.EntityManager;
        var runner = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        var robot = em.CreateEntity(typeof(ProgramExecutor), typeof(RobotAttack), typeof(RobotMotion), typeof(LocalTransform));
        em.SetComponentData(robot, new ProgramExecutor { Robot = robot });
        var execution = new ProgramExecution();
        em.AddComponentObject(robot, execution);
        var book = new RuleBook();
        var draft = MakeProgram(book);
        void Start(float paint, double ready = 0)
        {
            execution.SetProgram(RuleCompiler.Compile(draft, book));
            em.SetComponentData(robot, new RobotAttack { Cost = 0.5f, Paint = paint, ReadyAt = ready });
            runner.Update();
        }

        Start(0);
        Check(execution.SourceBlockId == "line-0-0", "Default must wait");
        draft.Lines[0].Actions[0].OnlyIfEnoughPaint = true;
        Start(0.4f);
        Check(execution.SourceBlockId == "line-0-1" && !em.GetComponentData<RobotAttack>(robot).FireRequested, "Skip");
        Start(0.5f, 1);
        Check(!em.GetComponentData<RobotAttack>(robot).FireRequested, "Cooldown");
        Start(0.5f);
        var attack = em.GetComponentData<RobotAttack>(robot);
        Check(attack.FireRequested && attack.Paint == 0, "Exact cost");
    }

    static void CheckPush(Type obstacle, bool travel, bool rebound)
    {
        using var shape = Unity.Physics.SphereCollider.Create(new SphereGeometry { Radius = 1 });
        bool fixedBody = obstacle == typeof(ArenaSurface);
        using var physics = new PhysicsWorld(fixedBody ? 1 : 0, fixedBody ? 0 : 1, 0);
        using var world = new World("Rebound");
        var em = world.EntityManager;
        var runner = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        var robot = em.CreateEntity(typeof(ProgramExecutor), typeof(RobotMotion), typeof(RobotIdentity),
            typeof(PhysicsVelocity), typeof(RobotAttack), typeof(LocalTransform), typeof(PhysicsCollider));
        em.SetComponentData(robot, new ProgramExecutor { Robot = robot });
        em.SetComponentData(robot, new PhysicsCollider { Value = shape });
        em.SetComponentData(robot, new RobotMotion { PushSpeed = 9, PushDistance = 4, AccelerationTime = 0.2f, BrakingTime = 0.2f });
        em.SetComponentData(robot, new RobotAttack { Kind = RobotKind.Push, Paint = 1, Cost = 1, SpringDistance = 2 });
        var execution = new ProgramExecution();
        em.AddComponentObject(robot, execution);
        var book = new RuleBook();
        var draft = MakeProgram(book);
        draft.Lines[0].Actions[0].OnlyIfEnoughPaint = true;
        execution.SetProgram(RuleCompiler.Compile(draft, book));
        var block = em.CreateEntity(typeof(Wall), typeof(WallSpring), typeof(PhysicsCollider),
            typeof(PhysicsVelocity), typeof(LocalTransform), typeof(PostTransformMatrix));
        em.SetComponentData(block, new PhysicsCollider { Value = shape });
        var wall = em.CreateEntity(ComponentType.ReadWrite(obstacle));
        if (obstacle == typeof(PivotGate)) em.AddComponent<ArenaDivider>(wall);
        var bodies = physics.Bodies;
        bodies[0] = new Unity.Physics.RigidBody
        {
            Entity = wall, Collider = shape, Scale = 1,
            WorldFromBody = new RigidTransform(quaternion.identity, new float3(0, -4, 0))
        };
        em.AddComponentData(em.CreateEntity(), new PhysicsWorldSingleton { PhysicsWorld = physics });

        void Push(float offset, double time)
        {
            em.SetComponentData(robot, LocalTransform.FromPosition(new float3(0, offset, 0)));
            em.SetComponentData(block, LocalTransform.FromPosition(new float3(0, offset - 2, 0)));
            world.SetTime(new TimeData(time, 1f / 60));
            runner.Update();
        }
        if (travel) Push(0.2f, 1);
        Push(0, 1.1);
        Check((em.GetComponentData<WallSpring>(block).Pusher == robot) == rebound &&
            (em.GetComponentData<RobotAttack>(robot).ReboundUntil > 1.1) == rebound, obstacle.Name + " travel=" + travel);
        if (travel) Check(em.GetComponentData<PhysicsVelocity>(block).Linear.y < 0, "Push interrupted after spending paint");
    }
}

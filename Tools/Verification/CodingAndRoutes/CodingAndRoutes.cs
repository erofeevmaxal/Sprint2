using System;
using System.Reflection;
using System.Linq;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using UnityEditor.SceneManagement;
using Sprint2.Balance;
using Sprint2.Composition;
using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class CodingAndRoutes
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static void Check(bool value, string label)
    {
        if (!value) throw new Exception(label);
    }

    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only");
        var hud = AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Game/Presentation/Simulation/ArenaHud.mat");
        Check(hud.passCount == 2 && !ShaderUtil.ShaderHasError(hud.shader), "Portrait shader");
        bool sandbox = SoloSession.Sandbox;
        try
        {
            SoloSession.Sandbox = false;
            Timing();
            Traffic();
            EditorControls();
            Gates();
        }
        finally { SoloSession.Sandbox = sandbox; }
        return "PASS: shader, frozen orders, bonus, versions, sandbox, traffic, movement menus, row transfer, gates";
    }

    static void Gates()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/WorldObjects.unity",OpenSceneMode.Single);
        var gates = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ArenaDividerAuthoring>())
            .Where(d => d.Rotates).ToArray();
        Check(gates.Length == 4,"Four gates");
        foreach (var gate in gates)
        {
            bool horizontal = math.abs(gate.transform.up.x) > .5f;
            Check(horizontal == (gate.ObjectId == 31001 || gate.ObjectId == 31002),gate.name);
            foreach (int side in new[]{-1,1})
            {
                var pivot = new PivotGate { Horizontal = horizontal };
                pivot.Push(horizontal ? new float2(1,0) : new float2(0,1),
                    horizontal ? new float2(0,side) : new float2(-side,0));
                Check(pivot.RemainingAngle == side * math.PIHALF && pivot.Horizontal != horizontal,"Gate torque");
            }
        }
    }

    static Entity Robot(EntityManager em, int team, float x)
    {
        var e = em.CreateEntity(typeof(RobotIdentity), typeof(ProgramExecutor), typeof(LocalTransform),
            typeof(NavigateIntent), typeof(ActionProgress), typeof(RobotMotion), typeof(PhysicsVelocity),
            typeof(MoveIntent), typeof(TurnIntent));
        em.SetComponentData(e, new RobotMotion { Radius = 1.1f, Speed = 4, TurnSpeed = 5, AccelerationTime = .2f });
        em.SetComponentData(e, LocalTransform.FromPositionRotation(new float3(x,0,0),quaternion.RotateZ(-math.PI/2)));
        em.SetComponentData(e, new ProgramExecutor { Robot = e, Player = team, ProgramSlot = -1 });
        em.SetComponentEnabled<NavigateIntent>(e, false);
        em.AddComponentObject(e, new ProgramExecution());
        em.AddComponentObject(e, new RobotRoute());
        return e;
    }

    static void Timing()
    {
        var file = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Balance/Match/Round.json");
        var balance = JsonUtility.FromJson<RoundBalance>(file.text);
        Check(balance.CodingElixir == 4, "Configured bonus");
        using var world = new World("Coding", WorldFlags.Editor);
        var em = world.EntityManager;
        var group = world.GetOrCreateSystemManaged<RobotSimulationGroup>();
        var deploy = world.GetOrCreateSystemManaged<DeploymentSystem>();
        group.AddSystemToUpdateList(deploy);
        group.AddSystemToUpdateList(world.GetOrCreateSystemManaged<RoundClockSystem>());
        var match = em.CreateEntity(typeof(MatchState), typeof(RoundClock), typeof(RoundRoster));
        em.SetComponentData(match, new MatchState { Running = true });
        em.SetComponentData(match, new RoundRoster { MaxElixir = 10, ElixirPerSecond = 1, CodingElixir = balance.CodingElixir });
        em.SetComponentData(match, new RoundClock { Duration = 600, Elapsed = 60 });
        em.AddBuffer<CodingWindow>(match).Add(balance.CodingTimes[0]);
        var players = em.AddBuffer<PlayerDeployment>(match);
        players.Add(new PlayerDeployment { Elixir = 2 });
        players.Add(new PlayerDeployment { Elixir = 9 });
        var a = Robot(em,0,0);
        var b = Robot(em,1,4);
        var prefab = Robot(em,0,0);
        em.AddComponent<Prefab>(prefab);
        em.AddComponent<RobotHome>(prefab);
        em.AddComponent<Sprint2.WorldObjects.Selection.ObjectReferenceId>(prefab);
        em.AddComponent<Sprint2.Affiliation.ColorAffiliation>(prefab);
        em.AddBuffer<RobotRosterEntry>(match).Add(new RobotRosterEntry { Prefab = prefab, Cost = 3 });
        for (int x = 9; x <= 11; x++)
        for (int y = 9; y <= 11; y++)
        {
            var cell = em.CreateEntity(typeof(ArenaCell),typeof(CellOwner));
            em.SetComponentData(cell,new ArenaCell { Coordinate = new int2(x,y) });
            em.SetComponentData(cell,new CellOwner { Value = TerritoryOwner.Blue });
        }
        var book = new RuleBook();
        var draft = book.Add();
        var line = new RuleLine { Test = new RuleBlock(BlockKind.Always), Actions = { new RuleBlock(BlockKind.Wait) } };
        draft.Lines.Add(line);
        var old = RuleCompiler.Compile(draft,book);
        deploy.Assign(0,a,0,old);
        deploy.Assign(1,b,0,old);
        world.SetTime(new TimeData(60,1));
        group.Update();
        line.Actions[0].Amount++;
        var latest = RuleCompiler.Compile(draft,book);
        void UpdateAll() => typeof(DeploymentSystem).GetMethod("UpdateAll",Hidden).Invoke(deploy,new object[]{0,0,latest});
        UpdateAll();
        group.Update();
        UpdateAll();
        group.Update();
        Check(em.GetComponentObject<ProgramExecution>(a).Program == latest &&
            (uint)typeof(ProgramExecution).GetField("AssignmentSequence",Hidden).GetValue(em.GetComponentObject<ProgramExecution>(a)) == 2 &&
            em.GetComponentObject<ProgramExecution>(b).Program == old, "Only stale own programs");
        players = em.GetBuffer<PlayerDeployment>(match);
        Check(players[0].Elixir == 6 && players[1].Elixir == 10, "One capped bonus, no regen");
        deploy.Deploy(0,0,new int2(10,10));
        group.Update();
        players = em.GetBuffer<PlayerDeployment>(match);
        Check(players[0].NextSlot == 1 && players[0].Elixir == 3, "Paid deployment while frozen");
        Check(em.GetComponentData<RoundClock>(match).Elapsed == 60, "Frozen clock");
        SoloSession.Sandbox = true;
        em.SetComponentData(match, new RoundClock { Duration = 600, Elapsed = 60 });
        group.Update();
        Check(em.GetComponentData<RoundClock>(match).Elapsed == 61, "Sandbox advances");
    }

    static void Traffic()
    {
        var mesh = NavMesh.AddNavMeshData(AssetDatabase.LoadAssetAtPath<NavMeshData>(
            "Assets/Game/Robots/Navigation/Assets/ArenaNavigation.asset"));
        try
        {
            using var world = new World("Traffic", WorldFlags.Editor);
            world.SetTime(new TimeData(1,.02f));
            var em = world.EntityManager;
            var nav = world.GetOrCreateSystemManaged<NavigateToObjectSystem>();
            var a = Robot(em,0,11);
            var b = Robot(em,0,13.4f);
            foreach (var e in new[]{a,b})
            {
                em.SetComponentData(e, new NavigateIntent { FixedPoint = true, Point = new float2(6,0), PathId = 1 });
                em.SetComponentEnabled<NavigateIntent>(e,true);
            }
            nav.Update();
            Check(em.GetComponentData<PhysicsVelocity>(a).Linear.x < 0 &&
                math.lengthsq(em.GetComponentData<PhysicsVelocity>(b).Linear) == 0, "Follower yields");
            em.SetComponentEnabled<NavigateIntent>(a,false);
            nav.Update();
            Check(em.GetComponentData<PhysicsVelocity>(b).Linear.x < 0, "Reservation released");
        }
        finally { mesh.Remove(); }
    }

    static void EditorControls()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/RuleEditor.prefab");
        var root = UnityEngine.Object.Instantiate(prefab);
        try
        {
            var editor = root.GetComponent<RuleEditor>();
            object Call(string method, params object[] args) => typeof(RuleEditor).GetMethod(method,Hidden).Invoke(editor,args);
            void Set(string field,object value) => typeof(RuleEditor).GetField(field,Hidden).SetValue(editor,value);
            var book = new RuleBook();
            var marker = book.Place(Vector2.one);
            var draft = book.Add();
            var move = new RuleBlock(BlockKind.Patrol) { Point = 2, End = 3 };
            var first = new RuleLine { Test = new RuleBlock(BlockKind.Always), Actions = { move } };
            draft.Lines.Add(first);
            draft.Lines.Add(new RuleLine { Test = new RuleBlock(BlockKind.Signal) });
            Set("book",book);
            var modes = ((string,Action)[])Call("MovementModes",move,(Action)(()=>{}));
            modes[2].Item2();
            Check(!move.PathMove && move.Point == marker.Id && move.End == 0 && first.Valid(book),"Path to position");
            Call("DrawRows");
            Set("reorderLine",first);
            Set("reorderAction",move);
            Set("insertion",editor.Clear);
            float secondTop = (float)Call("LineTop",1);
            Check((bool)Call("PlaceAt",new Vector2(180,-secondTop-12),true) && first.Actions.Count == 0 &&
                draft.Lines[1].Actions[0] == move,"Drag single action to empty row");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}

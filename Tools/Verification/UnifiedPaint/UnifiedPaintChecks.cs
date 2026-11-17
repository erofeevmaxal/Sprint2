using System;
using System.Linq;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Cannon;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Selection;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

public static class UnifiedPaintChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        CheckFlight();
        CheckControls();
        CheckCannon();
        CheckAssets();
        return "Passed: immediate enemy-cell recolor; own/neutral cell pass-through; range exhaustion ground paint; " +
            "diagonal and negative-boundary traversal; first solid vs first enemy ordering; gradual wall paint; " +
            "distance-only cannon on/off for enemy and neutral owners; sensor and command agree at range boundary; " +
            "disabled cannon does not fire; enabled cannon spends paint and emits shared projectiles with random ranges; " +
            "Blockly roundtrip, variable initialization, prefab registration. No Play Mode or physics simulation.";
    }

    private static void CheckFlight()
    {
        using var scene = new ProjectileFixture();
        scene.SetCell(1, 0, TerritoryOwner.Blue);
        scene.SetCell(2, 0, TerritoryOwner.Red);
        var first = scene.Bullet(new float2(0.5f), new float2(1, 0), 8);
        scene.Tick(1);
        Check(!scene.Manager.Exists(first) && scene.Owner(2, 0) == TerritoryOwner.Blue,
            "Enemy cell was skipped or failed to stop/recolor.");
        Check(scene.Manager.GetComponentData<WallPaint>(scene.Wall).Blue == 0, "Wall behind enemy paint was hit.");

        var own = scene.Bullet(new float2(0.5f), new float2(1, 0), 8);
        scene.Tick(0.25f);
        Check(scene.Manager.Exists(own), "Own or neutral ground stopped the bullet.");
        Check(math.abs(scene.Manager.GetComponentData<PaintProjectile>(own).Remaining - 5.5f) < 0.001f,
            "Remaining range did not decrease with travel distance.");
        scene.Tick(1);
        Check(!scene.Manager.Exists(own) && scene.Manager.GetComponentData<WallPaint>(scene.Wall).Blue == 1,
            "Shared projectile did not gradually paint the first wall.");

        var exhausted = scene.Bullet(new float2(0.5f, 2.5f), new float2(1, 0), 2.2f);
        scene.Tick(1);
        Check(!scene.Manager.Exists(exhausted) && scene.Owner(2, 2) == TerritoryOwner.Blue &&
            scene.Owner(1, 2) == TerritoryOwner.Neutral, "Range exhaustion did not paint only the final ground cell.");

        scene.SetCell(3, 3, TerritoryOwner.Red);
        var diagonal = scene.Bullet(new float2(0.5f), math.normalize(new float2(1, 1)), 10);
        scene.Tick(1);
        Check(!scene.Manager.Exists(diagonal) && scene.Owner(3, 3) == TerritoryOwner.Blue,
            "Fast diagonal projectile skipped enemy paint.");

        scene.SetCell(-1, 5, TerritoryOwner.Red);
        var negative = scene.Bullet(new float2(0, 5.5f), new float2(-1, 0), 4);
        scene.Tick(1);
        Check(!scene.Manager.Exists(negative) && scene.Owner(-1, 5) == TerritoryOwner.Blue,
            "Negative traversal from an exact cell boundary failed.");

        scene.SetCell(5, 0, TerritoryOwner.Red);
        var solid = scene.Bullet(new float2(3.5f, 0.5f), new float2(1, 0), 5);
        scene.Tick(1);
        Check(!scene.Manager.Exists(solid) && scene.Owner(5, 0) == TerritoryOwner.Red &&
            scene.Manager.GetComponentData<WallPaint>(scene.Wall).Blue == 2,
            "Enemy paint behind a solid took precedence over the wall.");

        scene.SetCell(2, 8, TerritoryOwner.Blue);
        var red = scene.Bullet(new float2(0.5f, 8.5f), new float2(1, 0), 8, AffiliationColor.Red);
        scene.Tick(1);
        Check(!scene.Manager.Exists(red) && scene.Owner(2, 8) == TerritoryOwner.Red,
            "Red projectile failed to stop on and recolor blue paint.");
    }

    private static void CheckControls()
    {
        UBlockly.Blockly.Dispose();
        UBlockly.Blockly.Init();
        using var world = new World("Cannon block Edit Mode checks");
        var manager = world.EntityManager;
        var robot = manager.CreateEntity(typeof(RobotIdentity), typeof(LocalTransform), typeof(ColorAffiliation));
        manager.SetComponentData(robot, LocalTransform.Identity);
        manager.SetComponentData(robot, new ColorAffiliation { Color = AffiliationColor.Blue });
        var cannon = manager.CreateEntity(typeof(WorldObject), typeof(CannonLauncher), typeof(LocalTransform), typeof(ColorAffiliation));
        manager.AddComponentData(cannon, new ObjectReferenceId { Value = 1 });
        manager.SetComponentData(cannon, new WorldObject { Type = WorldObjectType.Building, Building = BuildingKind.Cannon });
        manager.SetComponentData(cannon, new ColorAffiliation { Color = AffiliationColor.Red });
        var executor = manager.CreateEntity(typeof(ProgramExecutor));
        manager.SetComponentData(executor, new ProgramExecutor { Robot = robot });
        var interpreter = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();

        bool Execute(bool enabled, float distance)
        {
            manager.SetComponentData(cannon, LocalTransform.FromPosition(new float3(distance, 0, 0)));
            string xml = Document("<block type='unit_launch_cannon'><field name='ENABLED'>" +
                (enabled ? "TRUE" : "FALSE") + "</field><value name='ENTITY'><block type='unit_nearest_building'/></value></block>");
            Check(BlockProgramCompiler.TryCompile(xml, out var program, out var error), error?.Message);
            var execution = new ProgramExecution();
            execution.SetProgram(program);
            if (manager.HasComponent<ProgramExecution>(executor)) manager.RemoveComponent<ProgramExecution>(executor);
            manager.AddComponentObject(executor, execution);
            interpreter.Update();
            return execution.LastActionSucceeded;
        }

        Check(Execute(true, BuildingInteraction.Range), "Cannot control an enemy-owned cannon at the range boundary.");
        Check(manager.GetComponentData<CannonLauncher>(cannon).Enabled, "Enable command failed.");
        var context = new ObjectProgramContext(manager, robot, new ProgramExecution());
        var sensor = new WorldExpression<bool>("sensor", WorldValue.BuildingAvailable,
            new ObjectExpression("target", ObjectQuery.Building));
        Check(context.ReadWorld(sensor), "Availability sensor disagrees with accepted command.");
        Check(!Execute(false, BuildingInteraction.Range + 0.01f), "Out-of-range command succeeded.");
        Check(!context.ReadWorld(sensor) && manager.GetComponentData<CannonLauncher>(cannon).Enabled,
            "Out-of-range sensor or failed-command state is wrong.");
        Check(Execute(false, 1) && !manager.GetComponentData<CannonLauncher>(cannon).Enabled,
            "Disable command failed.");
        manager.SetComponentData(cannon, new ColorAffiliation { Color = AffiliationColor.Neutral });
        Check(Execute(true, 1), "Ownership incorrectly restricts the control command.");

        string value = "<block type='unit_create'><field name='NAME'>Доступна</field><value name='VALUE'>" +
            "<block type='unit_building_available'><value name='ENTITY'><block type='unit_nearest_building'/></value></block>" +
            "</value></block>";
        Check(BlockProgramCompiler.TryCompile(Document(value), out var variables, out var variableError), variableError?.Message);
        var assignment = variables.InitialState.Body.Commands[0];
        var variableExecution = new ProgramExecution();
        variableExecution.SetProgram(variables);
        manager.RemoveComponent<ProgramExecution>(executor);
        manager.AddComponentObject(executor, variableExecution);
        interpreter.Update();
        Check(variableExecution.Variables.TryGetValue("Доступна", out var available) && available is true,
            "Availability sensor cannot initialize a boolean variable.");

        var workspace = new UBlockly.Workspace();
        try
        {
            UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(Document(value)), workspace);
            Check(BlockProgramCompiler.TryCompile(UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(workspace)),
                out _, out var error), error?.Message);
        }
        finally { workspace.Dispose(); }
    }

    private static void CheckCannon()
    {
        using var scene = new ProjectileFixture();
        var manager = scene.Manager;
        // Use a clear row so aiming, rather than the fixture wall, determines whether it fires.
        var cannon = manager.CreateEntity(typeof(CannonLauncher), typeof(LocalTransform), typeof(ColorAffiliation));
        var turret = manager.CreateEntity(typeof(LocalTransform));
        var barrel = manager.CreateEntity(typeof(LocalTransform));
        manager.SetComponentData(cannon, LocalTransform.FromPosition(new float3(0, 7, 0)));
        manager.SetComponentData(cannon, new ColorAffiliation { Color = AffiliationColor.Blue });
        manager.SetComponentData(turret, LocalTransform.Identity);
        manager.SetComponentData(barrel, LocalTransform.Identity);
        var drop = manager.CreateEntity(typeof(Prefab), typeof(LocalTransform));
        manager.SetComponentData(cannon, new CannonLauncher
        {
            PaintDrop = drop, Turret = turret, Barrel = barrel, Owner = AffiliationColor.Blue,
            MinimumRange = 3, MaximumRange = 12, BurstSize = 3, ShotSpeed = 17,
            ShotInterval = 0.13f, BurstInterval = 1.3f, PaintPerShot = 5
        });
        var supply = manager.CreateEntity(typeof(PaintSource), typeof(LocalTransform), typeof(ColorAffiliation));
        manager.SetComponentData(supply, LocalTransform.FromPosition(new float3(0, 7, 0)));
        manager.SetComponentData(supply, new ColorAffiliation { Color = AffiliationColor.Blue });
        manager.SetComponentData(supply, new PaintSource { Amount = 1000 });
        scene.SetCell(0, 7, TerritoryOwner.Blue);
        var system = scene.World.GetOrCreateSystemManaged<CannonFireSystem>();
        scene.World.SetTime(new TimeData(0, 0.2f));
        system.Update();
        using var query = manager.CreateEntityQuery(typeof(PaintProjectile));
        Check(query.CalculateEntityCount() == 0, "Cannon fired before enable command.");
        var gun = manager.GetComponentData<CannonLauncher>(cannon);
        gun.Enabled = true;
        manager.SetComponentData(cannon, gun);
        for (int i = 0; i < 20; i++)
        {
            scene.World.SetTime(new TimeData(i + 1, 1));
            system.Update();
        }
        using var shots = query.ToComponentDataArray<PaintProjectile>(Allocator.Temp);
        Check(shots.Length >= 3, "Enabled cannon did not emit a burst of shared projectiles.");
        Check(shots.All(shot => shot.Remaining >= 3 && shot.Remaining <= 12) &&
            shots.Select(shot => shot.Remaining).Distinct().Count() > 1, "Cannon ranges are not randomized within limits.");
        Check(manager.GetComponentData<PaintSource>(supply).Amount == 1000 - shots.Length * 5,
            "Cannon paint cost changed.");
    }

    private static void CheckAssets()
    {
        foreach (string type in new[] { "unit_launch_cannon", "unit_building_available" })
            Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Programming/Blocks/Prefabs/Block_" + type + ".prefab") != null,
                "Missing saved block prefab: " + type);
        var bullet = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Robots/Shooting/Prefabs/RobotBullet.prefab");
        Check(bullet.GetComponent<Sprint2.Robots.Shooting.RobotBulletAuthoring>().SplashPrefab != null,
            "Robot bullet lost its shared splash prefab.");
    }

    private static string Document(string commands) => "<xml><block type='unit_state'><field name='NAME'>Основное</field>" +
        "<field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field><next>" + commands +
        "</next></block></xml>";

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }

    private sealed class ProjectileFixture : IDisposable
    {
        public readonly World World = new World("Shared paint projectile Edit Mode checks");
        public EntityManager Manager => World.EntityManager;
        public readonly Entity Wall;
        private readonly Entity source;
        private PhysicsWorld physics;
        private BlobAssetReference<Unity.Physics.Collider> collider;
        private readonly System.Collections.Generic.Dictionary<int2, Entity> cells = new();
        private double time;

        public ProjectileFixture()
        {
            var manager = Manager;
            var match = manager.CreateEntity(typeof(MatchState));
            manager.SetComponentData(match, new MatchState { Running = true });
            source = manager.CreateEntity(typeof(RobotIdentity));
            Wall = manager.CreateEntity(typeof(WorldObject), typeof(WallPaint), typeof(ColorAffiliation));
            manager.SetComponentData(Wall, new WorldObject { Type = WorldObjectType.Wall });
            manager.SetComponentData(Wall, new WallPaint { Capacity = 10 });
            for (int y = -2; y <= 10; y++)
            for (int x = -6; x <= 12; x++)
            {
                var cell = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
                var coordinate = new int2(x, y);
                manager.SetComponentData(cell, new ArenaCell { Coordinate = coordinate });
                manager.SetComponentData(cell, new CellOwner { Value = TerritoryOwner.Neutral });
                cells[coordinate] = cell;
            }
            collider = Unity.Physics.SphereCollider.Create(new SphereGeometry { Radius = 0.25f }, CollisionFilter.Default);
            physics = new PhysicsWorld(1, 0, 0);
            var bodies = physics.StaticBodies;
            bodies[0] = new RigidBody
            {
                Entity = Wall, Collider = collider, Scale = 1,
                WorldFromBody = new RigidTransform(quaternion.identity, new float3(4.5f, 0.5f, 0))
            };
            physics.CollisionWorld.BuildBroadphase(ref physics, 0.1f, float3.zero);
            var singleton = manager.CreateEntity(typeof(PhysicsWorldSingleton));
            manager.SetComponentData(singleton, new PhysicsWorldSingleton { PhysicsWorld = physics });
        }

        public void SetCell(int x, int y, TerritoryOwner owner) =>
            Manager.SetComponentData(cells[new int2(x, y)], new CellOwner { Value = owner });

        public TerritoryOwner Owner(int x, int y) => Manager.GetComponentData<CellOwner>(cells[new int2(x, y)]).Value;

        public Entity Bullet(float2 position, float2 direction, float range, AffiliationColor color = AffiliationColor.Blue)
        {
            var bullet = Manager.CreateEntity(typeof(PaintProjectile), typeof(LocalTransform), typeof(ColorAffiliation));
            Manager.SetComponentData(bullet, new PaintProjectile { Source = source, Direction = direction, Remaining = range, Speed = 10 });
            Manager.SetComponentData(bullet, LocalTransform.FromPosition(new float3(position, -0.3f)));
            Manager.SetComponentData(bullet, new ColorAffiliation { Color = color });
            return bullet;
        }

        public void Tick(float delta)
        {
            time += delta;
            World.SetTime(new TimeData(time, delta));
            World.GetOrCreateSystemManaged<PaintProjectileSystem>().Update();
        }

        public void Dispose()
        {
            World.Dispose();
            physics.Dispose();
            collider.Dispose();
        }
    }
}

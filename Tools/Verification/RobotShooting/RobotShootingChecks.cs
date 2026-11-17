using System;
using System.Linq;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Match;
using Sprint2.WorldObjects.Paint;
using Sprint2.Programming;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model.Commands;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

public static class RobotShootingChecks
{
    public static string Run()
    {
        string result = RunMechanics();
        var draft = Newtonsoft.Json.Linq.JObject.Parse(ProgramStorage.Load("Автосохранение-0"));
        Check((string)draft["programs"][1] == ProgramExamples.PaintFigureBlocks, "Robot 2 demonstration is not installed in the saved draft.");
        return result;
    }

    public static string RunMechanics()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        CheckPaint();
        CheckCompiler();
        CheckWeapon();
        CheckProjectiles();
        CheckRobotBaking();
        CheckWorldKinds();
        return "Passed: 70% capture, full-capacity replacement and neutrality; Blockly demo roundtrip and target types; blocking cooldown, paint cost, continuous stop/restart, aiming and random ranges; first-obstacle hits, ignored ground and range limit; all four baked robots use configured bullet prefabs. No Play Mode or game loop.";
    }

    private static void CheckPaint()
    {
        var paint = new WallPaint { Capacity = 10 };
        for (int i = 0; i < 6; i++) Check(paint.Add(AffiliationColor.Blue) == AffiliationColor.Neutral, "Captured below 70%.");
        Check(paint.Add(AffiliationColor.Blue) == AffiliationColor.Blue, "70% must capture.");
        for (int i = 0; i < 3; i++) paint.Add(AffiliationColor.Red);
        Check(paint.Blue == 7 && paint.Red == 3, "Free capacity was not filled first.");
        Check(paint.Add(AffiliationColor.Red) == AffiliationColor.Neutral, "Below 70% must neutralize.");
        for (int i = 0; i < 3; i++) paint.Add(AffiliationColor.Red);
        Check(paint.Blue == 3 && paint.Red == 7, "Replacement must preserve capacity.");
        Check(paint.Add(AffiliationColor.Red) == AffiliationColor.Red, "Opponent failed to capture.");
        for (int i = 0; i < 20; i++) paint.Add(AffiliationColor.Red);
        Check(paint.Red == 10 && paint.Blue == 0, "Capacity overflow.");
        var small = new WallPaint { Capacity = 3 };
        small.Add(AffiliationColor.Blue);
        Check(small.Add(AffiliationColor.Blue) == AffiliationColor.Neutral, "Rounding captured 2/3 below 70%.");
        Check(small.Add(AffiliationColor.Blue) == AffiliationColor.Blue, "Small capacity capture failed.");
    }

    private static void CheckCompiler()
    {
        UBlockly.Blockly.Dispose();
        UBlockly.Blockly.Init();
        var workspace = new UBlockly.Workspace();
        try
        {
            UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(ProgramExamples.PaintFigureBlocks), workspace);
            string xml = UBlockly.Xml.DomToText(UBlockly.Xml.WorkspaceToDom(workspace));
            Check(BlockProgramCompiler.TryCompile(xml, out var program, out var error), error?.Message);
            Check(program.States.Count == 3 && program.InitialState.Name == "Подготовка", "Demo lost its states.");
        }
        finally { workspace.Dispose(); }
        string position = "<value name='TARGET'><block type='unit_map_point'><field name='POINT'>1;2|Точка</field></block></value>";
        string entity = "<value name='TARGET'><block type='unit_self'/></value>";
        foreach (string target in new[] { position, entity })
        foreach (string type in new[] { "unit_shoot_target", "unit_start_shooting_target" })
            Check(Compile(type, target) is ShootingCommand, "Target command did not compile.");
        var random = (ShootingCommand)Compile("unit_shooting_range", "<field name='RANDOM'>TRUE</field>");
        Check(random.RandomRange && random.Range == null, "Random range should not require a numeric input.");
        string wrong = Document("<block type='unit_shoot_target'><value name='TARGET'><block type='unit_int'><field name='VALUE'>1</field></block></value></block>");
        Check(!BlockProgramCompiler.TryCompile(wrong, out _, out _), "Numeric target was accepted.");
        Check(Enum.GetValues(typeof(Sprint2.Programming.Model.Expressions.ObjectKind)).Length == 4, "Expected four selectable object kinds.");
    }

    private static void CheckWeapon()
    {
        using var world = new World("Robot weapon edit-mode checks");
        var manager = world.EntityManager;
        var prefab = manager.CreateEntity(typeof(Prefab), typeof(PaintProjectile), typeof(ColorAffiliation), typeof(LocalTransform));
        var robot = manager.CreateEntity(typeof(RobotWeapon), typeof(RobotPaint), typeof(RobotMotion), typeof(PhysicsVelocity), typeof(LocalTransform), typeof(ColorAffiliation));
        manager.SetComponentData(robot, LocalTransform.Identity);
        manager.SetComponentData(robot, new ColorAffiliation { Color = AffiliationColor.Blue });
        manager.SetComponentData(robot, new RobotPaint { Amount = 5, Capacity = 20 });
        manager.SetComponentData(robot, new RobotMotion { TurnSpeed = math.PI });
        manager.SetComponentData(robot, new RobotWeapon { BulletPrefab = prefab, Cooldown = 0.5f, Range = 5, MaximumRange = 5, BulletSpeed = 12, ReadyAt = 1 });
        var executor = manager.CreateEntity(typeof(ProgramExecutor));
        manager.SetComponentData(executor, new ProgramExecutor { Robot = robot });
        Check(BlockProgramCompiler.TryCompile(Document("<block type='unit_shoot' id='first'><next><block type='unit_shoot' id='second'><next><block type='unit_wait'><field name='SECONDS'>100</field></block></next></block></next></block>"), out var program, out var error), error?.Message);
        var execution = new ProgramExecution(); execution.SetProgram(program); manager.AddComponentObject(executor, execution);
        var interpreter = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        var weapon = world.GetOrCreateSystemManaged<RobotShootingSystem>();
        void Tick(double time, float delta) { world.SetTime(new TimeData(time, delta)); interpreter.Update(); weapon.Update(); }
        Tick(0, 0.1f);
        Check(Count(manager) == 0 && execution.SourceBlockId == "first", "Single shot did not wait for cooldown.");
        Tick(0.5, 0.1f);
        Check(Count(manager) == 0, "Shot fired before cooldown.");
        Tick(1, 0.1f); Tick(1.1, 0.1f); Tick(1.2, 0.1f);
        Check(Count(manager) == 1 && execution.SourceBlockId == "second", "Second shot did not block.");
        Tick(1.5, 0.1f);
        Check(Count(manager) == 2 && manager.GetComponentData<RobotPaint>(robot).Amount == 3, "Shot cost or cooldown failed.");
        manager.RemoveComponent<ProgramExecution>(executor);
        var setting = manager.GetComponentData<RobotWeapon>(robot);
        setting.Continuous = true; setting.AimAtPosition = true; setting.Position = new float2(5, 0); setting.ReadyAt = 0;
        manager.SetComponentData(robot, setting);
        manager.SetComponentData(robot, new RobotPaint { Amount = 2, Capacity = 20 });
        world.SetTime(new TimeData(2, 0.1f)); weapon.Update();
        Check(Count(manager) == 2, "Aimed shot fired before turning.");
        world.SetTime(new TimeData(2.4, 1)); weapon.Update();
        Check(Count(manager) == 3, "Aimed shot failed after turning.");
        using (var shots = manager.CreateEntityQuery(typeof(PaintProjectile)))
        using (var bullets = shots.ToComponentDataArray<PaintProjectile>(Allocator.Temp))
            Check(bullets.Any(shot => shot.Direction.x > 0.99f), "Robot did not face its target.");
        world.SetTime(new TimeData(3, 0.1f)); weapon.Update();
        Check(!manager.GetComponentData<RobotWeapon>(robot).Continuous && Count(manager) == 4, "Continuous fire did not stop on empty paint.");
        manager.SetComponentData(robot, new RobotPaint { Amount = 20, Capacity = 20 });
        world.SetTime(new TimeData(4, 0.1f)); weapon.Update();
        Check(Count(manager) == 4, "Refill unexpectedly restarted fire.");
        setting = manager.GetComponentData<RobotWeapon>(robot); setting.Continuous = true; setting.RandomRange = true;
        manager.SetComponentData(robot, setting);
        for (int i = 0; i < 20; i++) { world.SetTime(new TimeData(5 + i, 0.1f)); weapon.Update(); }
        using var query = manager.CreateEntityQuery(typeof(PaintProjectile));
        using var ranges = query.ToComponentDataArray<PaintProjectile>(Allocator.Temp);
        Check(ranges.All(shot => shot.Remaining >= 1 && shot.Remaining <= 5), "Random range outside limits.");
        Check(ranges.Select(shot => shot.Remaining).Distinct().Count() > 1, "Random range did not vary.");
    }

    private static void CheckProjectiles()
    {
        using var world = new World("Robot bullet collision queries");
        var manager = world.EntityManager;
        var match = manager.CreateEntity(typeof(MatchState)); manager.SetComponentData(match, new MatchState { Running = true });
        var source = manager.CreateEntity(typeof(RobotIdentity));
        var ground = manager.CreateEntity();
        var near = manager.CreateEntity(typeof(WorldObject), typeof(WallPaint), typeof(ColorAffiliation));
        var far = manager.CreateEntity(typeof(WorldObject), typeof(WallPaint), typeof(ColorAffiliation));
        foreach (var wall in new[] { near, far })
        {
            manager.SetComponentData(wall, new WorldObject { Type = WorldObjectType.Wall });
            manager.SetComponentData(wall, new WallPaint { Capacity = 10 });
        }
        var collider = Unity.Physics.SphereCollider.Create(new SphereGeometry { Radius = 0.25f }, CollisionFilter.Default);
        var physics = new PhysicsWorld(4, 0, 0);
        try
        {
            var bodies = physics.StaticBodies;
            var entities = new[] { source, ground, near, far };
            for (int i = 0; i < entities.Length; i++) bodies[i] = new RigidBody
            {
                Entity = entities[i], Collider = collider, WorldFromBody = new RigidTransform(quaternion.identity, new float3(i == 3 ? 4 : i, 0, 0)), Scale = 1
            };
            physics.CollisionWorld.BuildBroadphase(ref physics, 0.1f, float3.zero);
            var singleton = manager.CreateEntity(typeof(PhysicsWorldSingleton));
            manager.SetComponentData(singleton, new PhysicsWorldSingleton { PhysicsWorld = physics });
            var system = world.GetOrCreateSystemManaged<PaintProjectileSystem>();
            Entity Bullet(float2 direction, float speed) {
                var entity = manager.CreateEntity(typeof(PaintProjectile), typeof(LocalTransform), typeof(ColorAffiliation));
                manager.SetComponentData(entity, new PaintProjectile { Source = source, Direction = direction, Speed = speed, Remaining = 5 });
                manager.SetComponentData(entity, LocalTransform.Identity);
                manager.SetComponentData(entity, new ColorAffiliation { Color = AffiliationColor.Blue });
                return entity;
            }
            var hit = Bullet(new float2(1, 0), 20);
            world.SetTime(new TimeData(0, 1)); system.Update();
            Check(!manager.Exists(hit), "Hit bullet survived.");
            Check(manager.GetComponentData<WallPaint>(near).Blue == 1 && manager.GetComponentData<WallPaint>(far).Blue == 0, "Ground blocked shot or first obstacle was skipped.");
            var travel = Bullet(new float2(0, 1), 12);
            world.SetTime(new TimeData(0.25, 0.25f)); system.Update();
            Check(manager.Exists(travel) && math.abs(manager.GetComponentData<LocalTransform>(travel).Position.y - 3) < 0.001f, "Free flight failed.");
            world.SetTime(new TimeData(0.5, 0.25f)); system.Update();
            Check(!manager.Exists(travel), "Bullet exceeded five cells.");
        }
        finally { physics.Dispose(); collider.Dispose(); }
    }

    private static void CheckRobotBaking()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Sprint2.Editor.SimulationSceneSetup.ScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Sprint2.Editor.SimulationSceneSetup.ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
        try
        {
            using var store = new BlobAssetStore(128);
            using var world = new World("Robot shooting baking", WorldFlags.Conversion);
            var assembly = typeof(Baker<>).Assembly;
            var settingsType = assembly.GetType("Unity.Entities.BakingSettings", true);
            var settings = Activator.CreateInstance(settingsType);
            settingsType.GetProperty("BlobAssetStore").SetValue(settings, store);
            assembly.GetType("Unity.Entities.BakingUtility", true).GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { world, scene.GetRootGameObjects(), settings });
            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(RobotWeapon));
            Check(query.CalculateEntityCount() == 4, "Not all robots received their default weapon.");
            using var weapons = query.ToComponentDataArray<RobotWeapon>(Allocator.Temp);
            foreach (var weapon in weapons) Check(weapon.BulletPrefab != Entity.Null && manager.HasComponent<PaintProjectile>(weapon.BulletPrefab)
                && weapon.Range == 5 && weapon.Cooldown == 0.5f, "Weapon prefab/config was not baked.");
        }
        finally { if (opened) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); }
    }

    private static int Count(EntityManager manager) { using var query = manager.CreateEntityQuery(typeof(PaintProjectile)); return query.CalculateEntityCount(); }

    private static void CheckWorldKinds()
    {
        Check(Enum.GetValues(typeof(WorldObjectType)).Length == 4, "World must contain exactly four object categories.");
        const string path = "Assets/Game/Scenes/WorldObjects.unity";
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
        try
        {
            using var store = new BlobAssetStore(128);
            using var world = new World("Building subtype spawn checks", WorldFlags.Conversion);
            var assembly = typeof(Baker<>).Assembly;
            var settings = Activator.CreateInstance(assembly.GetType("Unity.Entities.BakingSettings", true));
            settings.GetType().GetProperty("BlobAssetStore").SetValue(settings, store);
            assembly.GetType("Unity.Entities.BakingUtility", true).GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { world, scene.GetRootGameObjects(), settings });
            world.GetOrCreateSystemManaged<Sprint2.Arena.Spawning.InitialWorldSpawnSystem>().Update();
            var manager = world.EntityManager;
            using var points = manager.CreateEntityQuery(typeof(Sprint2.Arena.Spawning.SpawnPoint));
            using var entries = points.ToComponentDataArray<Sprint2.Arena.Spawning.SpawnPoint>(Allocator.Temp);
            Check(entries.Count(point => point.Building == BuildingKind.Base) == 2, "Base points lost their building subtype.");
            foreach (var point in entries)
            {
                if (point.Type != WorldObjectType.Building) continue;
                Check(manager.Exists(point.SpawnedEntity), "A building failed to spawn.");
                var item = manager.GetComponentData<WorldObject>(point.SpawnedEntity);
                Check(item.Type == WorldObjectType.Building, "Building received another category.");
                Check((point.Building == BuildingKind.Base) == (item.Building == BuildingKind.Base), "Base and POI pools mixed.");
            }
            using var walls = manager.CreateEntityQuery(typeof(WallPaint));
            using var paint = walls.ToComponentDataArray<WallPaint>(Allocator.Temp);
            var authoredWalls = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<WallAuthoring>()).ToArray();
            Check(paint.Length == authoredWalls.Length && paint.Length > 0, "Baking lost active figures.");
            using var figures = walls.ToEntityArray(Allocator.Temp);
            foreach (var figure in figures)
            {
                int id = manager.GetComponentData<Sprint2.WorldObjects.Selection.ObjectReferenceId>(figure).Value;
                Check(manager.GetComponentData<WallPaint>(figure).Capacity == authoredWalls.Single(item => item.ObjectId == id).PaintCapacity,
                    "Figure capacity differs from its authoring component.");
            }
        }
        finally { if (opened) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true); }
    }
    private static Command Compile(string type, string inputs) {
        Check(BlockProgramCompiler.TryCompile(Document("<block type='" + type + "'>" + inputs + "</block>"), out var program, out var error), error?.Message);
        return program.InitialState.Body.Commands[0];
    }
    private static string Document(string body) => "<xml><block type='unit_state'><field name='NAME'>Main</field><field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field><next>" + body + "</next></block></xml>";
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
}

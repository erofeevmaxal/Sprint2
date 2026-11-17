using System;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Equipment;
using Sprint2.Match;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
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

public static class UpgradeChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        CheckPattern();
        CheckRemotePaint();
        CheckRicochet();
        return "Passed: repeated pickups and +60% capacity without free paint; capped 5 directions × 2 layers × 3 delayed bullets; per-bullet multiplicative discount and low-paint stop; remote connected-source selection, disconnected cells, radius stacks and nearest-point offset; wall paint ×4, reflected direction and exactly one bounce. No Play Mode or physics simulation.";
    }

    static void CheckPattern()
    {
        using var world = new World("Upgrade pattern Edit Mode");
        var manager = world.EntityManager;
        var robot = manager.CreateEntity(typeof(RobotWeapon), typeof(RobotPaint), typeof(RobotEquipment),
            typeof(LocalTransform), typeof(ColorAffiliation));
        manager.SetComponentData(robot, LocalTransform.Identity);
        manager.SetComponentData(robot, new ColorAffiliation { Color = AffiliationColor.Blue });
        manager.SetComponentData(robot, new RobotPaint { BaseCapacity = 20, Capacity = 20, Amount = 20 });
        manager.AddBuffer<CollectedUpgrade>(robot);
        for (int i = 0; i < 2; i++)
        {
            var item = manager.CreateEntity(typeof(ModulePickup), typeof(LocalTransform), typeof(ObjectReferenceId));
            manager.SetComponentData(item, LocalTransform.Identity);
            manager.SetComponentData(item, new ModulePickup { Kind = ModuleKind.PaintStorage, Radius = 1 });
            Check(ModuleEquipment.TryCollect(manager, robot, item, 1, false), "Storage pickup failed.");
            Check(!ModuleEquipment.TryCollect(manager, robot, item, 1, false), "Collected the same item twice.");
        }
        var paint = manager.GetComponentData<RobotPaint>(robot);
        Check(math.abs(paint.Capacity - 32) < 0.001f && paint.Amount == 20, "Storage must add 30% of base without filling.");
        foreach (var kind in new[]
        {
            ModuleKind.ExtraBullet, ModuleKind.ExtraBullet, ModuleKind.ParallelLayer, ModuleKind.ParallelLayer,
            ModuleKind.SideSpray, ModuleKind.SideSpray, ModuleKind.SideSpray,
            ModuleKind.PaintEfficiency, ModuleKind.PaintEfficiency, ModuleKind.WallPainting, ModuleKind.WallPainting
        }) manager.GetBuffer<CollectedUpgrade>(robot).Add(new CollectedUpgrade { Kind = kind });
        var effects = UpgradeEffects.Read(manager, robot);
        Check(effects.Layers == 2 && effects.Directions == 5 && effects.WallStrength == 4, "Pattern caps or strength are wrong.");
        var prefab = manager.CreateEntity(typeof(Prefab), typeof(PaintProjectile), typeof(LocalTransform), typeof(ColorAffiliation));
        manager.SetComponentData(robot, new RobotWeapon
        {
            BulletPrefab = prefab, BulletSpeed = 12, Cooldown = 0.5f, Range = 5, MaximumRange = 5, SingleRequested = true
        });
        manager.SetComponentData(robot, new RobotPaint { Amount = 100, Capacity = 100 });
        var system = world.GetOrCreateSystemManaged<RobotShootingSystem>();
        Tick(0, 10);
        Tick(0.05, 10);
        Tick(0.101, 20);
        Tick(0.202, 30);
        paint = manager.GetComponentData<RobotPaint>(robot);
        Check(math.abs(paint.Amount - (100 - 30 * 0.88f * 0.88f)) < 0.001f, "Not every bullet was charged the discounted cost.");
        Check(manager.GetComponentData<RobotWeapon>(robot).ShotsFired == 1, "Extra bullets changed the logical shot counter.");
        using (var query = manager.CreateEntityQuery(typeof(PaintProjectile)))
        using (var bullets = query.ToComponentDataArray<PaintProjectile>(Allocator.Temp))
            foreach (var bullet in bullets)
                Check(bullet.Direction.y < -0.97f && bullet.WallStrength == 4, "Spray is too wide or lost wall upgrade.");

        var weapon = manager.GetComponentData<RobotWeapon>(robot);
        weapon.SingleRequested = true;
        manager.SetComponentData(robot, weapon);
        manager.SetComponentData(robot, new RobotPaint { Amount = 0.78f, Capacity = 100 });
        Tick(1, 31);
        Tick(1.11, 31);
        Check(manager.GetComponentData<RobotPaint>(robot).Amount >= 0, "Paint went negative.");

        void Tick(double time, int expected)
        {
            world.SetTime(new TimeData(time, 0.05f));
            system.Update();
            using var query = manager.CreateEntityQuery(typeof(PaintProjectile));
            Check(query.CalculateEntityCount() == expected, "Wrong number of bullets at " + time);
        }
    }

    static void CheckRemotePaint()
    {
        using var world = new World("Remote paint Edit Mode");
        var manager = world.EntityManager;
        for (int x = 0; x <= 5; x++) Cell(new int2(x, 0));
        Cell(new int2(5, 7)); // Same colour, disconnected from the source.
        var source = manager.CreateEntity(typeof(PaintSource), typeof(LocalTransform), typeof(ColorAffiliation));
        manager.SetComponentData(source, new PaintSource { Amount = 40, Capacity = 100 });
        manager.SetComponentData(source, LocalTransform.FromPosition(new float3(0.5f, 0.5f, 0)));
        manager.SetComponentData(source, new ColorAffiliation { Color = AffiliationColor.Blue });
        var robot = manager.CreateEntity(typeof(RobotPaint), typeof(LocalTransform), typeof(ColorAffiliation));
        manager.SetComponentData(robot, new RobotPaint { Capacity = 20 });
        manager.SetComponentData(robot, new ColorAffiliation { Color = AffiliationColor.Blue });
        manager.SetComponentData(robot, LocalTransform.FromPosition(new float3(5.5f, 3.5f, 0)));
        manager.AddBuffer<CollectedUpgrade>(robot);
        Check(RobotPaintTransfer.FindSource(manager, robot) == Entity.Null, "Robot without upgrade reached distant paint.");
        manager.GetBuffer<CollectedUpgrade>(robot).Add(new CollectedUpgrade { Kind = ModuleKind.RemotePaint });
        Check(RobotPaintTransfer.FindSource(manager, robot) == source, "Distant connected cell did not supply paint.");
        Check(RobotPaintTransfer.TryNearestConnectedPoint(manager, robot, out var near) &&
            math.distance(near, new float2(5.5f, 3.5f)) < 0.001f, "Nearest point should remain at an already valid robot position.");
        Check(RobotPaintTransfer.Take(manager, robot, 7), "Remote Take failed.");
        Check(manager.GetComponentData<RobotPaint>(robot).Amount == 7 &&
            manager.GetComponentData<PaintSource>(source).Amount == 33, "Remote transfer lost paint conservation.");
        manager.SetComponentData(robot, LocalTransform.FromPosition(new float3(5.5f, 7.5f, 0)));
        Check(RobotPaintTransfer.FindSource(manager, robot) == Entity.Null, "Disconnected cell supplied paint beyond radius.");
        Check(RobotPaintTransfer.TryNearestConnectedPoint(manager, robot, out near) && near.y > 5.4f && near.y < 5.5f,
            "Nearest connected point ignored the upgraded take radius.");
        manager.GetBuffer<CollectedUpgrade>(robot).Add(new CollectedUpgrade { Kind = ModuleKind.RemotePaint });
        Check(RobotPaintTransfer.FindSource(manager, robot) == source, "Second remote upgrade did not stack radius.");
        manager.SetComponentData(source, new PaintSource { Capacity = 100 });
        Check(RobotPaintTransfer.FindSource(manager, robot, float.Epsilon) == Entity.Null, "Empty source accepted for transfer.");

        void Cell(int2 coordinate)
        {
            var cell = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
            manager.SetComponentData(cell, new ArenaCell { Coordinate = coordinate });
            manager.SetComponentData(cell, new CellOwner { Value = TerritoryOwner.Blue });
        }
    }

    static void CheckRicochet()
    {
        using var world = new World("Ricochet Edit Mode");
        var manager = world.EntityManager;
        var match = manager.CreateEntity(typeof(MatchState));
        manager.SetComponentData(match, new MatchState { Running = true });
        var left = Wall();
        var right = Wall();
        var collider = Unity.Physics.SphereCollider.Create(new SphereGeometry { Radius = 0.25f }, CollisionFilter.Default);
        var physics = new PhysicsWorld(2, 0, 0);
        try
        {
            var bodies = physics.StaticBodies;
            bodies[0] = new RigidBody { Entity = left, Collider = collider, Scale = 1,
                WorldFromBody = new RigidTransform(quaternion.identity, new float3(-2.5f, 0, 0)) };
            bodies[1] = new RigidBody { Entity = right, Collider = collider, Scale = 1,
                WorldFromBody = new RigidTransform(quaternion.identity, new float3(2.5f, 0, 0)) };
            physics.CollisionWorld.BuildBroadphase(ref physics, 0.1f, float3.zero);
            var singleton = manager.CreateEntity(typeof(PhysicsWorldSingleton));
            manager.SetComponentData(singleton, new PhysicsWorldSingleton { PhysicsWorld = physics });
            var bullet = manager.CreateEntity(typeof(PaintProjectile), typeof(LocalTransform), typeof(ColorAffiliation));
            manager.SetComponentData(bullet, LocalTransform.Identity);
            manager.SetComponentData(bullet, new ColorAffiliation { Color = AffiliationColor.Blue });
            manager.SetComponentData(bullet, new PaintProjectile
                { Direction = new float2(1, 0), Remaining = 12, Speed = 10, BouncesLeft = 1, WallStrength = 4 });
            var system = world.GetOrCreateSystemManaged<PaintProjectileSystem>();
            world.SetTime(new TimeData(0.5, 0.5f)); system.Update();
            Check(manager.Exists(bullet), "Bullet failed to ricochet.");
            var reflected = manager.GetComponentData<PaintProjectile>(bullet);
            Check(reflected.BouncesLeft == 0 && reflected.Direction.x < -0.999f, "Wrong reflected direction or bounce budget.");
            Check(manager.GetComponentData<WallPaint>(right).Blue == 4, "Bounce failed to paint the first wall ×4.");
            world.SetTime(new TimeData(1, 0.5f)); system.Update();
            Check(!manager.Exists(bullet) && manager.GetComponentData<WallPaint>(left).Blue == 4,
                "Bullet exceeded its one bounce or did not paint its second impact.");
        }
        finally { physics.Dispose(); collider.Dispose(); }

        Entity Wall()
        {
            var wall = manager.CreateEntity(typeof(WallPaint), typeof(ColorAffiliation));
            manager.SetComponentData(wall, new WallPaint { Capacity = 10 });
            manager.AddBuffer<ArenaWallTriangle>(wall);
            return wall;
        }
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

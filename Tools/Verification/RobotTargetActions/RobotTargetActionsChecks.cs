using System;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Paint;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;

public static class RobotTargetActionsChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only");
        CheckAiming();
        CheckContact();
        CheckExplicitDistance();
        return "PASS: start waits for aiming; continuous fire follows body direction; collider contact and explicit distance 1 approach. No Play Mode.";
    }

    private static void CheckAiming()
    {
        using var world = new World("One-time aim verification");
        var manager = world.EntityManager;
        var prefab = manager.CreateEntity(typeof(Prefab), typeof(PaintProjectile), typeof(ColorAffiliation), typeof(LocalTransform));
        var robot = manager.CreateEntity(typeof(RobotWeapon), typeof(RobotPaint), typeof(RobotMotion),
            typeof(PhysicsVelocity), typeof(LocalTransform), typeof(ColorAffiliation));
        manager.SetComponentData(robot, LocalTransform.Identity);
        manager.SetComponentData(robot, new ColorAffiliation { Color = AffiliationColor.Blue });
        manager.SetComponentData(robot, new RobotPaint { Amount = 20, Capacity = 20 });
        manager.SetComponentData(robot, new RobotMotion { TurnSpeed = math.PI });
        manager.SetComponentData(robot, new RobotWeapon { BulletPrefab = prefab, Cooldown = 0.1f, Range = 5, MaximumRange = 5 });
        var executor = manager.CreateEntity(typeof(ProgramExecutor));
        manager.SetComponentData(executor, new ProgramExecutor { Robot = robot });
        string xml = "<xml><block type='unit_state'><field name='NAME'>Main</field><field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field><next>"
            + "<block type='unit_start_shooting_target' id='aim'><value name='TARGET'><block type='unit_map_point'><field name='POINT'>3;0|Point</field></block></value>"
            + "<next><block type='unit_wait' id='after'><field name='SECONDS'>10</field></block></next></block></next></block></xml>";
        Check(BlockProgramCompiler.TryCompile(xml, out var program, out var error), error?.Message);
        var execution = new ProgramExecution();
        execution.SetProgram(program);
        manager.AddComponentObject(executor, execution);
        var runner = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        var shooting = world.GetOrCreateSystemManaged<RobotShootingSystem>();

        world.SetTime(new TimeData(0, 0.1f));
        runner.Update(); shooting.Update(); runner.Update();
        Check(execution.SourceBlockId == "aim", "Program advanced before aiming completed");
        world.SetTime(new TimeData(1, 1));
        shooting.Update(); runner.Update(); runner.Update();
        Check(execution.SourceBlockId == "after", "Program did not advance after aiming");
        var weapon = manager.GetComponentData<RobotWeapon>(robot);
        Check(!weapon.AimAtPosition && weapon.Target == Entity.Null && weapon.Continuous, "Continuous aim was retained");

        manager.SetComponentData(robot, LocalTransform.Identity);
        world.SetTime(new TimeData(2, 0.1f));
        shooting.Update();
        Check(math.abs(manager.GetComponentData<LocalTransform>(robot).Rotation.value.z) < 0.001f, "Shooting rotated the body again");
        using var query = manager.CreateEntityQuery(typeof(PaintProjectile));
        using var bullets = query.ToComponentDataArray<PaintProjectile>(Unity.Collections.Allocator.Temp);
        bool forward = false;
        foreach (var bullet in bullets) forward |= bullet.Direction.y < -0.99f;
        Check(forward, "Continuous shots did not follow the new body direction");
    }

    private static void CheckContact()
    {
        using var world = new World("Contact distance verification");
        var manager = world.EntityManager;
        var robotCollider = Unity.Physics.SphereCollider.Create(new SphereGeometry { Radius = 0.55f }, CollisionFilter.Default);
        var targetCollider = Unity.Physics.SphereCollider.Create(new SphereGeometry { Radius = 0.25f }, CollisionFilter.Default);
        try
        {
            var robot = manager.CreateEntity(typeof(PhysicsCollider), typeof(LocalTransform));
            var target = manager.CreateEntity(typeof(PhysicsCollider), typeof(LocalTransform));
            manager.SetComponentData(robot, LocalTransform.FromPosition(new float3(3, 0, 0)));
            manager.SetComponentData(target, LocalTransform.Identity);
            manager.SetComponentData(robot, new PhysicsCollider { Value = robotCollider });
            manager.SetComponentData(target, new PhysicsCollider { Value = targetCollider });
            var type = typeof(RobotMotion).Assembly.GetType("Sprint2.Robots.Navigation.TargetContactDistance");
            var args = new object[] { manager, robot, target, default(float3), 0f };
            bool found = (bool)type.GetMethod("TryGetApproach", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
            Check(found && math.abs(((float3)args[3]).x - 0.8f) < 0.001f && math.abs((float)args[4] - 2.2f) < 0.001f,
                "Contact approach does not match collider surfaces");
        }
        finally { robotCollider.Dispose(); targetCollider.Dispose(); }
    }

    private static void CheckExplicitDistance()
    {
        using var world = new World("Explicit distance contact verification");
        var manager = world.EntityManager;
        var robotCollider = Unity.Physics.SphereCollider.Create(new SphereGeometry { Radius = 0.55f }, CollisionFilter.Default);
        var targetCollider = Unity.Physics.SphereCollider.Create(new SphereGeometry { Radius = 1.2f }, CollisionFilter.Default);
        try
        {
            var robot = manager.CreateEntity(typeof(PhysicsCollider), typeof(LocalTransform), typeof(PhysicsVelocity), typeof(RobotMotion));
            var target = manager.CreateEntity(typeof(PhysicsCollider), typeof(LocalTransform));
            manager.SetComponentData(robot, LocalTransform.FromPositionRotation(new float3(4, 0, 0), quaternion.RotateZ(-math.PI / 2)));
            manager.SetComponentData(target, LocalTransform.Identity);
            manager.SetComponentData(robot, new PhysicsCollider { Value = robotCollider });
            manager.SetComponentData(target, new PhysicsCollider { Value = targetCollider });
            manager.SetComponentData(robot, new RobotMotion { Speed = 4, TurnSpeed = math.PI, AccelerationTime = 0.2f });
            var executor = manager.CreateEntity(typeof(ProgramExecutor), typeof(NavigateIntent), typeof(ActionProgress));
            manager.SetComponentData(executor, new ProgramExecutor { Robot = robot });
            manager.SetComponentData(executor, new NavigateIntent { Target = target, StopDistance = 1 });
            manager.SetComponentData(executor, new ActionProgress { Status = ActionStatus.Requested });
            manager.AddComponentObject(executor, new RobotRoute());
            var execution = new ProgramExecution();
            manager.AddComponentObject(executor, execution);
            world.SetTime(new TimeData(0, 0.1f));
            var navigation = world.GetOrCreateSystemManaged<NavigateToObjectSystem>();
            navigation.Update();
            Check(manager.GetComponentData<ActionProgress>(executor).Status == ActionStatus.Running
                && manager.GetComponentData<PhysicsVelocity>(robot).Linear.x < 0, "Distance 1 failed to approach a large target");
            manager.SetComponentData(robot, LocalTransform.FromPosition(new float3(1.77f, 0, 0)));
            navigation.Update();
            Check(manager.GetComponentData<ActionProgress>(executor).Status == ActionStatus.Completed
                && execution.LastActionSucceeded, "Distance 1 did not finish at physical contact");
        }
        finally { robotCollider.Dispose(); targetCollider.Dispose(); }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

using System;
using Sprint2.Affiliation;
using Sprint2.Equipment;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Paint;
using Unity.Core;
using Unity.Entities;
using Unity.Transforms;
using UnityEditor;

public static class PaintRecoveryChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        using var world = new World("Paint recovery checks");
        var manager = world.EntityManager;
        var prefab = manager.CreateEntity(typeof(Prefab), typeof(PaintProjectile), typeof(ColorAffiliation), typeof(LocalTransform));
        var robot = manager.CreateEntity(typeof(RobotWeapon), typeof(RobotPaint), typeof(LocalTransform), typeof(ColorAffiliation));
        manager.SetComponentData(robot, LocalTransform.Identity);
        manager.SetComponentData(robot, new ColorAffiliation { Color = AffiliationColor.Blue });
        manager.SetComponentData(robot, new RobotPaint { Capacity = 20, RefillPerSecond = 5 });
        manager.SetComponentData(robot, new RobotWeapon
        {
            BulletPrefab = prefab, Cooldown = 0.1f, Continuous = true
        });
        var refill = world.GetOrCreateSystemManaged<PaintRefillSystem>();
        var shooting = world.GetOrCreateSystemManaged<RobotShootingSystem>();
        using var shots = manager.CreateEntityQuery(typeof(PaintProjectile));

        world.SetTime(new TimeData(0, 0.1f));
        shooting.Update();
        Check(shots.CalculateEntityCount() == 0 && manager.GetComponentData<RobotWeapon>(robot).Continuous,
            "Empty robot must preserve continuous fire without firing.");
        refill.Update();
        shooting.Update();
        Check(shots.CalculateEntityCount() == 0 && manager.GetComponentData<RobotPaint>(robot).Amount == 0.5f,
            "Refill rate or minimum shot cost is wrong.");

        world.SetTime(new TimeData(0.1, 0.1f));
        refill.Update();
        shooting.Update();
        Check(shots.CalculateEntityCount() == 1 && manager.GetComponentData<RobotPaint>(robot).Amount == 0,
            "Continuous fire did not resume and spend one paint after refill.");
        Check(Math.Abs(manager.GetComponentData<LocalTransform>(shots.GetSingletonEntity()).Scale - 0.32f) < 0.00001f,
            "Robot bullet was not doubled in size.");

        var weapon = manager.GetComponentData<RobotWeapon>(robot);
        weapon.Continuous = false;
        manager.SetComponentData(robot, weapon);
        var executor = manager.CreateEntity(typeof(ProgramExecutor));
        manager.SetComponentData(executor, new ProgramExecutor { Robot = robot });
        const string xml = "<xml><block type='unit_state'><field name='NAME'>Start</field><field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field>" +
            "<next><block type='unit_shoot' id='waiting-shot'/></next></block></xml>";
        Check(BlockProgramCompiler.TryCompile(xml, out var program, out var error), error?.Message);
        var execution = new ProgramExecution();
        execution.SetProgram(program);
        manager.AddComponentObject(executor, execution);
        var interpreter = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        interpreter.Update();
        shooting.Update();
        Check(manager.GetComponentData<RobotWeapon>(robot).SingleRequested && shots.CalculateEntityCount() == 1,
            "Single shot must wait instead of failing when paint is empty.");
        world.SetTime(new TimeData(0.3, 0.2f));
        refill.Update();
        shooting.Update();
        Check(shots.CalculateEntityCount() == 2 && !manager.GetComponentData<RobotWeapon>(robot).SingleRequested,
            "Queued single shot did not fire after refill.");

        world.SetTime(new TimeData(10, 10));
        refill.Update();
        Check(manager.GetComponentData<RobotPaint>(robot).Amount == 20, "Paint exceeded capacity.");
        return "PASS: 5 paint/s without sources; empty continuous and single shots wait and resume; shot cost retained; capacity clamp.";
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }
}

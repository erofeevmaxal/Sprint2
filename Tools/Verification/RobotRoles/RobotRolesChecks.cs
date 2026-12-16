using System;
using System.Linq;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Balance;
using Sprint2.Match;
using Sprint2.Presentation.Robots;
using Sprint2.Presentation.Simulation;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Combat;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using Body = Unity.Physics.SphereCollider;

public static class RobotRolesChecks
{
    static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
    }

    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only");
        var view = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Match/Prefabs/RoundRobotView.prefab")
            .GetComponent<RobotEntityView>();
        var cards = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab")
            .GetComponent<MatchControlsView>().RobotPortraits;
        Check(view.Bodies.Length == 5 && view.Bodies.Select(s => s.texture).SequenceEqual(cards), "Card/body mismatch");
        Check(view.Effects.sharedMaterial.shader.name == "Sprint2/Robots/Effects" &&
            !ShaderUtil.ShaderHasError(view.Effects.sharedMaterial.shader), "Effect shader missing or invalid");
        foreach (RobotKind kind in Enum.GetValues(typeof(RobotKind))) TestRole(kind);
        TestRebound();
        return "PASS: five saved bodies, portraits, effect material, fire timing, dash, spread, healing, shield, stun and rebound";
    }

    static void TestRole(RobotKind kind)
    {
        var name = new[] { "Shooter", "Turtle", "Healer", "Ram", "Push" }[(int)kind];
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Match/Prefabs/{name}.prefab");
        var data = prefab.GetComponent<RobotBodyAuthoring>();
        var stats = BalanceConfig.Read<RobotBalance>(data.Config);
        using var world = new World("Isolated role test");
        var em = world.EntityManager;
        var runner = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        var shooting = world.GetOrCreateSystemManaged<RobotShootingSystem>();
        var bullet = em.CreateEntity(typeof(Prefab), typeof(PaintProjectile), typeof(ColorAffiliation), typeof(LocalTransform));
        var robot = em.CreateEntity(typeof(ProgramExecutor), typeof(RobotMotion), typeof(PhysicsVelocity),
            typeof(RobotAttack), typeof(LocalTransform), typeof(RobotWeapon), typeof(CombatHealth),
            typeof(RobotIdentity), typeof(ColorAffiliation));
        var execution = new ProgramExecution();
        em.AddComponentObject(robot, execution);
        em.SetComponentData(robot, new ProgramExecutor { Robot = robot });
        em.SetComponentData(robot, LocalTransform.Identity);
        em.SetComponentData(robot, new RobotMotion { Radius = 1.1f, PushSpeed = stats.PushSpeed, PushDistance = stats.PushDistance,
            AccelerationTime = stats.AccelerationTime, BrakingTime = stats.BrakingTime });
        em.SetComponentData(robot, new CombatHealth { Current = 95, OnEnemyTerritory = true });
        em.SetComponentData(robot, new RobotWeapon { BulletPrefab = bullet, BulletSpeed = 12 });
        em.SetComponentData(robot, new RobotAttack
        {
            Kind = kind, Cost = stats.AttackCost, Cooldown = stats.AttackCooldown, MaxStamina = stats.MaxStamina,
            Stamina = stats.MaxStamina, Recharge = stats.AttackRecharge, Healing = stats.Healing,
            BurstCount = stats.BurstCount, BurstInterval = stats.BurstInterval, SpreadPairs = stats.AttackSpreadPairs,
            SpreadDegrees = stats.AttackSpreadDegrees, StunSeconds = stats.StunSeconds, ShieldSeconds = stats.ShieldSeconds,
            SpringDistance = stats.SpringDistance,
            Damage = stats.AttackDamage, DamageMultiplier = 1, ProjectileScale = stats.AttackProjectileScale
        });
        var book = new RuleBook();
        var program = book.Add();
        program.Lines.Add(new RuleLine { Test = new RuleBlock(BlockKind.Always), Actions = { new RuleBlock(BlockKind.Shoot) } });
        execution.SetProgram(RuleCompiler.Compile(program, book));
        using var query = em.CreateEntityQuery(typeof(PaintProjectile));
        void Tick(double now)
        {
            world.SetTime(new TimeData(now, 1f / 60));
            runner.Update();
            shooting.Update();
        }

        if (kind == RobotKind.Push)
        {
            using var collider = Body.Create(new SphereGeometry { Radius = 1.1f });
            em.AddComponentData(robot, new PhysicsCollider { Value = collider });
            var enemy = em.CreateEntity(typeof(RobotIdentity), typeof(RobotAttack), typeof(LocalTransform),
                typeof(PhysicsVelocity), typeof(PhysicsCollider), typeof(PhysicsMass));
            em.SetComponentData(enemy, LocalTransform.FromPosition(new float3(0, -2.2f, 0)));
            em.SetComponentData(enemy, new PhysicsCollider { Value = collider });
            em.SetComponentData(enemy, new PhysicsMass { InverseMass = 1 });
            em.SetComponentData(enemy, new RobotIdentity { Player = 1 });
            Tick(1);
            Check(em.GetComponentData<PhysicsVelocity>(enemy).Linear.y < 0 && RobotAttack.IsStunned(em, enemy, 3.99) &&
                !RobotAttack.IsStunned(em, enemy, 4), "Forward contact and stun");

            em.DestroyEntity(enemy);
            var block = em.CreateEntity(typeof(Wall), typeof(WallSpring), typeof(PhysicsCollider),
                typeof(PhysicsVelocity), typeof(LocalTransform));
            em.SetComponentData(block, new PhysicsCollider { Value = collider });
            em.SetComponentData(block, LocalTransform.FromPosition(new float3(0, -2.2f, 0)));
            var border = em.CreateEntity();
            em.AddBuffer<ArenaWallTriangle>(border);
            using var physics = new PhysicsWorld(1, 0, 0);
            var bodies = physics.StaticBodies;
            bodies[0] = new Unity.Physics.RigidBody
            {
                Entity = border, Collider = collider, Scale = 1,
                WorldFromBody = new RigidTransform(quaternion.identity, new float3(0, -4.55f, 0))
            };
            em.AddComponentData(em.CreateEntity(), new PhysicsWorldSingleton { PhysicsWorld = physics });
            Tick(1.02);
            var spring = em.GetComponentData<WallSpring>(block);
            Check(spring.Pusher == robot && spring.Direction.y < 0 && spring.Distance > 2 &&
                em.GetComponentData<RobotAttack>(robot).ReboundUntil > 1.3, "Wall contact starts rebound");
            return;
        }
        Tick(1);
        Check(em.GetComponentData<RobotAttack>(robot).Stamina == stats.MaxStamina - 1, "First shot charge " + kind);
        if (kind == RobotRoles.Ram)
        {
            float travel = 0;
            for (int i = 1; i <= 18; i++)
            {
                travel += -em.GetComponentData<PhysicsVelocity>(robot).Linear.y / 60;
                Check(query.IsEmpty, "Early ram pellets");
                Tick(1 + i / 60.0);
            }
            Check(math.abs(travel - 6.6f) < 0.01f && query.CalculateEntityCount() == 5, "Ram travel and volley");
            using var pellets = query.ToComponentDataArray<PaintProjectile>(Allocator.Temp);
            Check(pellets.Select(p => p.Direction.x).Distinct().Count() == 5 && pellets.Sum(p => p.Damage) == 55, "Ram damage");
        }
        if (kind == RobotRoles.Shooter)
        {
            Check(query.CalculateEntityCount() == 1, "First bullet");
            Tick(1.11);
            Check(query.CalculateEntityCount() == 2, "Second bullet");
            Tick(1.22);
            Check(query.CalculateEntityCount() == 3, "Third bullet");
            Tick(1.9);
            Check(query.CalculateEntityCount() == 3, "Gap between bursts");
        }
        if (kind == RobotRoles.Healer)
            Check(query.GetSingleton<PaintProjectile>().Healing == 20 &&
                data.BulletPrefab.GetComponent<MeshRenderer>().sharedMaterial.mainTexture.name == "Heart", "Healing texture");
        if (kind == RobotRoles.Turtle)
            Check(query.CalculateEntityCount() == 3 && em.GetComponentData<RobotAttack>(robot).ShieldUntil == 4, "Shield and spray");
    }

    static void TestRebound()
    {
        using var world = new World("Spring");
        var em = world.EntityManager;
        var block = em.CreateEntity(typeof(WallSpring), typeof(PostTransformMatrix), typeof(LocalTransform), typeof(PhysicsVelocity));
        var robot = em.CreateEntity(typeof(PhysicsVelocity));
        em.SetComponentData(block, LocalTransform.Identity);
        em.SetComponentData(block, new WallSpring { Pusher = robot, Direction = new float2(1, 0), Distance = 2.6f });
        var system = world.GetOrCreateSystemManaged<WallSpringSystem>();
        world.SetTime(new TimeData(0.16, 0.01f));
        system.Update();
        Check(em.GetComponentData<PostTransformMatrix>(block).Value.c0.x < 0.85f, "Block compression");
        world.SetTime(new TimeData(0.32, 0.01f));
        system.Update();
        float speed = em.GetComponentData<PhysicsVelocity>(block).Linear.x;
        Check(speed < 0 && speed == em.GetComponentData<PhysicsVelocity>(robot).Linear.x, "Rebound pair");
        world.SetTime(new TimeData(0.55, 0.01f));
        system.Update();
        Check(em.GetComponentData<PostTransformMatrix>(block).Value.Equals(float4x4.identity), "Shape restored");
    }
}

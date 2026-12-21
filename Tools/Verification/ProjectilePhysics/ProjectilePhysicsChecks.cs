using System;
using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Robots;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Combat;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Walls;
using Unity.Burst;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;

public static class ProjectilePhysicsChecks
{
    public static string Measure()
    {
        var checks = Run();
        using var scene = new Scene(-12, 12, -14, 14, -16, 16, -18, 18);
        for (int y = 1; y <= 30; y++)
        for (int x = -20; x < 21; x++)
            scene.SetCell(x, y, TerritoryOwner.Blue);

        var clock = new System.Diagnostics.Stopwatch();
        var samples = new double[120];
        string report = $"{checks} Burst enabled: {BurstCompiler.IsEnabled}. ";
        int count = 0;
        foreach (int total in new[] { 1, 200, 1000 })
        {
            for (; count < total; count++)
                scene.Bullet(12, new float2(count % 20 - 9.5f, 0.5f));

            for (int i = 0; i < 30; i++) scene.Tick(1f / 60);
            for (int i = 0; i < samples.Length; i++)
            {
                clock.Restart();
                scene.Tick(1f / 60);
                samples[i] = clock.Elapsed.TotalMilliseconds;
            }
            Array.Sort(samples);
            report += $"{count} flying: median {samples[60]:F3} ms, p95 {samples[113]:F3} ms. ";
        }

        using var impacts = new Scene();
        var drop = impacts.Manager.CreateEntity(typeof(Prefab), typeof(LocalTransform));
        for (int i = 0; i < 12; i++)
        {
            for (int x = -50; x < 50; x++)
            {
                impacts.SetCell(x, 0, TerritoryOwner.Red);
                var bullet = impacts.Bullet(12, new float2(x + 0.5f, 0.5f));
                var shot = impacts.Projectile(bullet);
                shot.SplashPrefab = drop;
                impacts.Manager.SetComponentData(bullet, shot);
            }
            clock.Restart();
            impacts.Tick(1f / 60);
            samples[i] = clock.Elapsed.TotalMilliseconds;
            var splashes = impacts.World.GetOrCreateSystemManaged<PaintSplashSystem>();
            impacts.World.SetTime(new TimeData(i + 1, 1));
            splashes.Update();
        }
        Array.Sort(samples, 0, 12);
        return report + $"100 impacts with splashes: median {samples[6]:F3} ms.";
    }

    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        CheckGround();
        CheckSimultaneousImpacts();
        CheckLifetime();
        CheckReflections();
        CheckRobotHits();
        CheckHealing();
        CheckShield();
        CheckFigures();
        CheckBuildings();
        CheckFigureVelocity();
        return "PASS: lifetime, allied pass-through, simultaneous hits, splashes, cell occupancy, reflections, figure paint and impulse, cleanup.";
    }

    private static void CheckSimultaneousImpacts()
    {
        using var scene = new Scene();
        var manager = scene.Manager;
        var drop = manager.CreateEntity(typeof(Prefab), typeof(LocalTransform));
        scene.SetCell(1, 0, TerritoryOwner.Red);
        scene.SetCell(2, 0, TerritoryOwner.Neutral);
        for (int i = 0; i < 2; i++)
        {
            var bullet = scene.Bullet(3);
            var shot = scene.Projectile(bullet);
            shot.SplashPrefab = drop;
            manager.SetComponentData(bullet, shot);
        }

        scene.Tick(1);
        Check(scene.Owner(1, 0) == TerritoryOwner.Blue && scene.Owner(2, 0) == TerritoryOwner.Blue,
            "The second shot ignored paint from the first shot in the same tick.");
        using var particles = manager.CreateEntityQuery(typeof(LocalTransform), typeof(ColorAffiliation));
        Check(particles.CalculateEntityCount() == 18, "Each impact should create nine particles.");
        scene.World.GetOrCreateSystemManaged<PaintSplashSystem>().Update();
        Check(particles.IsEmpty, "Expired splash particles were retained.");

        scene.SetCell(1, 0, TerritoryOwner.Red);
        scene.BlockCell(1, true);
        var passing = scene.Bullet(3);
        scene.Tick(1);
        Check(manager.Exists(passing) && scene.Owner(1, 0) == TerritoryOwner.Red, "Newly blocked cell was painted.");
        scene.BlockCell(1, false);
        scene.Bullet(3);
        scene.Tick(1);
        Check(scene.Owner(1, 0) == TerritoryOwner.Blue, "Newly unblocked cell was skipped.");
    }

    private static void CheckLifetime()
    {
        using var scene = new Scene();
        scene.Manager.SetComponentData(scene.Match, new MatchState { Running = true, ProjectileLifetimeSeconds = 0.75f });
        scene.SetCell(4, 0, TerritoryOwner.Red);
        var bullet = scene.Bullet(4);
        scene.Tick(0.5f);
        Check(scene.Manager.Exists(bullet) && math.abs(scene.Position(bullet).x - 2.5f) < 0.001f,
            "Projectile expired before the configured lifetime.");
        scene.Tick(0.5f);
        Check(!scene.Manager.Exists(bullet) && scene.Owner(4, 0) == TerritoryOwner.Red,
            "Projectile survived the deadline or hit ground after its time had expired.");
    }

    private static void CheckGround()
    {
        using var scene = new Scene(6);
        scene.SetCell(3, 0, TerritoryOwner.Red);
        var bullet = scene.Bullet(100);
        scene.Tick(1);
        Check(!scene.Manager.Exists(bullet) && scene.Owner(3, 0) == TerritoryOwner.Blue,
            "Fast bullet skipped the first enemy cell before the wall.");
        scene.SetCell(4, 0, TerritoryOwner.Neutral);
        bullet = scene.Bullet(100);
        scene.Tick(1);
        Check(!scene.Manager.Exists(bullet) && scene.Owner(4, 0) == TerritoryOwner.Blue, "Neutral ground was skipped.");

        scene.SetCell(-1, 0, TerritoryOwner.Red);
        bullet = scene.Bullet(10, new float2(0, 0.5f), new float2(-1, 0));
        scene.Tick(1);
        Check(!scene.Manager.Exists(bullet) && scene.Owner(-1, 0) == TerritoryOwner.Blue,
            "Shot starting on a negative cell boundary skipped its first cell.");
        scene.SetCell(3, 3, TerritoryOwner.Red);
        bullet = scene.Bullet(100, new float2(0.5f), math.normalize(new float2(1, 1)));
        scene.Tick(1);
        Check(!scene.Manager.Exists(bullet) && scene.Owner(3, 3) == TerritoryOwner.Blue, "Diagonal shot skipped enemy paint.");

        using var free = new Scene();
        bullet = free.Bullet(120);
        free.Tick(1);
        Check(free.Manager.Exists(bullet) && math.abs(free.Position(bullet).x - 120.5f) < 0.001f,
            "Bullet expired at a former distance limit.");
        var match = free.Manager.GetComponentData<MatchState>(free.Match);
        match.Running = false;
        match.Finished = true;
        free.Manager.SetComponentData(free.Match, match);
        free.Tick(1);
        Check(!free.Manager.Exists(bullet), "Finished match retained an unlimited projectile.");
    }

    private static void CheckReflections()
    {
        using (var scene = new Scene(2))
        {
            var bullet = scene.Bullet(4);
            scene.Tick(1);
            Check(scene.Manager.Exists(bullet) && scene.Projectile(bullet).Direction.x < -0.99f &&
                math.abs(scene.Position(bullet).x + 1) < 0.002f, "Perimeter did not reflect and consume the rest of the tick.");
        }
        using (var scene = new Scene(-2, 2))
        {
            var bullet = scene.Bullet(16);
            scene.Tick(1);
            Check(scene.Manager.Exists(bullet) && scene.Projectile(bullet).Bounces == 5,
                "The fifth bounce should still reflect.");
            scene.Tick(1);
            Check(!scene.Manager.Exists(bullet), "The sixth reflection must be absorbed across ticks.");

            bullet = scene.Bullet(100);
            scene.Tick(1);
            Check(!scene.Manager.Exists(bullet), "The bounce limit was ignored within a tick.");

            scene.Manager.SetComponentData(scene.Match, new MatchState { Running = true, ProjectileMaxBounces = 0 });
            bullet = scene.Bullet(2);
            scene.Tick(1);
            Check(!scene.Manager.Exists(bullet), "Zero should disable reflections.");
        }
        using (var scene = new Scene(2))
        {
            scene.SetCell(-2, 0, TerritoryOwner.Red);
            var bullet = scene.Bullet(5);
            scene.Tick(1);
            Check(!scene.Manager.Exists(bullet) && scene.Owner(-2, 0) == TerritoryOwner.Blue,
                "The reflected path missed enemy ground within the same tick.");
        }
        using (var scene = new Scene(2))
        {
            var bullet = scene.Bullet(2, new float2(0.5f, 0.6f));
            scene.Tick(1);
            var direction = scene.Projectile(bullet).Direction;
            Check(direction.x < -0.6f && direction.y > 0.7f && math.abs(math.length(direction) - 1) < 0.001f,
                "Reflection did not preserve the mirror angle and speed.");
        }
    }

    private static void CheckFigures()
    {
        foreach (var color in new[] { AffiliationColor.Blue, AffiliationColor.Red })
        foreach (int radius in new[] { 0, 1 })
        using (var scene = new Scene(2))
        {
            int blue = color == AffiliationColor.Blue ? 10 : 0;
            int red = color == AffiliationColor.Red ? 10 : 0;
            scene.Figure(color, math.max(0, blue - 1), math.max(0, red - 1));
            var target = scene.Targets[0];

            if (color == AffiliationColor.Red)
                for (int x = -1; x <= 2; x++) scene.SetCell(x, 0, TerritoryOwner.Red);

            var filling = scene.Bullet(3, color: color, radius: radius);
            scene.Tick(1);
            var full = scene.Manager.GetComponentData<WallPaint>(target);
            Check(!scene.Manager.Exists(filling) && full.Blue == blue && full.Red == red,
                "A friendly projectile did not refill the missing unit of paint.");

            scene.SetCell(1, 1, TerritoryOwner.Neutral);

            var bullet = scene.Bullet(3, color: color, radius: radius);
            scene.Tick(1);
            var paint = scene.Manager.GetComponentData<WallPaint>(scene.Targets[0]);
            Check(scene.Manager.Exists(bullet) && scene.Projectile(bullet).Direction.x < -0.99f &&
                math.abs(scene.Position(bullet).x) < 0.002f, "Friendly figure did not reflect the projectile.");
            Check(paint.Blue == blue && paint.Red == red && scene.Owner(1, 1) == TerritoryOwner.Neutral,
                "The reflected projectile painted the figure or adjacent ground.");
        }
        foreach (var color in new[] { AffiliationColor.Neutral, AffiliationColor.Red })
        using (var scene = new Scene(2))
        {
            scene.Figure(color, 0, color == AffiliationColor.Red ? 10 : 0);
            scene.SetCell(4, 0, TerritoryOwner.Red);
            var bullet = scene.Bullet(10, strength: 2);
            scene.Tick(1);
            var paint = scene.Manager.GetComponentData<WallPaint>(scene.Targets[0]);
            Check(!scene.Manager.Exists(bullet) && paint.Blue == (color == AffiliationColor.Red ? 0 : 2) &&
                paint.Red == (color == AffiliationColor.Red ? 8 : 0) && scene.Owner(4, 0) == TerritoryOwner.Red,
                "Foreign figure failed to absorb/fill its bar, or the projectile passed through.");
        }
        using (var scene = new Scene(2))
        {
            scene.Figure(AffiliationColor.Red, 0, 1);
            var capturing = scene.Bullet(3);
            scene.Tick(1);
            Check(!scene.Manager.Exists(capturing) &&
                scene.Manager.GetComponentData<ColorAffiliation>(scene.Targets[0]).Color == AffiliationColor.Neutral,
                "The last unit of enemy paint did not leave a gray figure.");
            var claiming = scene.Bullet(3);
            scene.Tick(1);
            Check(!scene.Manager.Exists(claiming) && scene.Manager.GetComponentData<WallPaint>(scene.Targets[0]).Blue == 1,
                "The next projectile did not start filling the new color.");
            var friendly = scene.Bullet(3);
            scene.Tick(1);
            Check(!scene.Manager.Exists(friendly) && scene.Manager.GetComponentData<WallPaint>(scene.Targets[0]).Blue == 2,
                "The partially painted friendly figure did not absorb the next projectile.");
        }
    }

    private static void CheckRobotHits()
    {
        foreach (var color in new[] { AffiliationColor.Blue, AffiliationColor.Red })
        {
            using var scene = new Scene(2, 4);
            var ally = scene.Targets[0];
            var enemy = scene.Targets[1];
            var enemyColor = color == AffiliationColor.Blue ? AffiliationColor.Red : AffiliationColor.Blue;
            foreach (var (robot, team) in new[] { (ally, color), (enemy, enemyColor) })
            {
                scene.Manager.RemoveComponent<ArenaWallTriangle>(robot);
                scene.Manager.AddComponent<RobotIdentity>(robot);
                scene.Manager.AddComponentData(robot, new ColorAffiliation { Color = team });
                scene.Manager.AddComponentData(robot, CombatHealth.Full(50));
            }
            if (color == AffiliationColor.Red)
                for (int x = 0; x <= 6; x++) scene.SetCell(x, 0, TerritoryOwner.Red);

            var bullet = scene.Bullet(6, color: color);
            scene.Tick(1);
            Check(!scene.Manager.Exists(bullet) && scene.Manager.GetComponentData<CombatHealth>(ally).Current == 50 &&
                scene.Manager.GetComponentData<CombatHealth>(enemy).Current == 40,
                "The projectile should pass through its allied robot and damage the enemy behind it.");
        }
    }

    private static void CheckHealing()
    {
        using var scene = new Scene(3);
        var target = scene.Targets[0];
        var em = scene.Manager;
        em.AddComponent<RobotIdentity>(target);
        em.AddComponentData(target, new ColorAffiliation { Color = AffiliationColor.Blue });
        em.AddComponentData(target, new CombatHealth { Current = 5, Maximum = 100 });
        for (int i = 0; i < 6; i++)
        {
            if (i == 5) em.SetComponentData(target, new ColorAffiliation { Color = AffiliationColor.Red });
            var bullet = scene.Bullet(7.8f);
            var shot = scene.Projectile(bullet);
            shot.Healing = 20;
            em.SetComponentData(bullet, shot);
            scene.Tick(0.1f);
            Check(em.GetComponentData<LocalTransform>(bullet).Rotation.value.z > 0, "Heart rotation");
            scene.Tick(0.3f);
            var hp = em.GetComponentData<CombatHealth>(target);
            Check(!em.Exists(bullet) && hp.Current == (i == 5 ? 90 : math.min(100, 25 + i * 20)), "Heal or damage");
        }
    }

    private static void CheckShield()
    {
        using var scene = new Scene();
        var em = scene.Manager;
        var tank = em.CreateEntity(typeof(RobotIdentity), typeof(RobotAttack), typeof(LocalTransform),
            typeof(ColorAffiliation), typeof(CombatHealth));
        em.SetComponentData(tank, new ColorAffiliation { Color = AffiliationColor.Red });
        em.SetComponentData(tank, LocalTransform.FromPosition(new float3(6.5f, 0.5f, 0)));
        em.SetComponentData(tank, CombatHealth.Full(190));
        em.SetComponentData(tank, new RobotAttack { Kind = RobotRoles.Turtle, ShieldUntil = 3, ShieldRadius = 3.6f });
        em.SetComponentData(scene.Match, new MatchState { Running = true, EnemyTerritoryDamagePerSecond = 20,
            ProjectileMaxBounces = 5 });
        scene.World.SetTime(new TimeData(1, 1));
        scene.World.GetOrCreateSystemManaged<CombatHealthSystem>().Update();
        Check(em.GetComponentData<CombatHealth>(tank).Current == 190, "Territory immunity");
        scene.World.GetOrCreateSystemManaged<TurtleShieldSystem>().Update();
        Check(scene.Owner(3, 0) == TerritoryOwner.Red && scene.Owner(2, 0) == TerritoryOwner.Blue, "Shield paint");
        var bullet = scene.Bullet(6);
        var shooter = em.CreateEntity(typeof(RobotIdentity));
        var shot = scene.Projectile(bullet);
        shot.Source = shooter;
        em.SetComponentData(bullet, shot);
        scene.Tick(0.41f);
        Check(em.Exists(bullet) && scene.Projectile(bullet).Direction.x < 0 &&
            scene.Projectile(bullet).Source == shooter && scene.Projectile(bullet).Bounces == 1 &&
            em.GetComponentData<ColorAffiliation>(bullet).Color == AffiliationColor.Blue, "Shield reflection");
        em.SetComponentData(scene.Match, new MatchState { Finished = true });
        scene.SetCell(3, 0, TerritoryOwner.Neutral);
        scene.World.GetOrCreateSystemManaged<TurtleShieldSystem>().Update();
        Check(scene.Owner(3, 0) == TerritoryOwner.Neutral, "Shield repainted a finished round");
    }

    private static void CheckBuildings()
    {
        foreach (var color in new[] { AffiliationColor.Blue, AffiliationColor.Red, AffiliationColor.Neutral })
        using (var scene = new Scene(2))
        {
            var target = scene.Targets[0];
            // Buildings use their WorldObject collider, without the wall footprint buffer.
            scene.Manager.RemoveComponent<ArenaWallTriangle>(target);
            scene.Manager.AddComponentData(target, new WorldObject { Type = WorldObjectType.Building });
            scene.Manager.AddComponentData(target, new ColorAffiliation { Color = color });
            var bullet = scene.Bullet(3);
            scene.Tick(1);
            if (color == AffiliationColor.Blue)
                Check(scene.Manager.Exists(bullet) && scene.Projectile(bullet).Direction.x < 0,
                    "Friendly building absorbed its projectile.");
            else
                Check(!scene.Manager.Exists(bullet), "Foreign or neutral building unexpectedly reflected.");

            if (color == AffiliationColor.Blue)
            {
                scene.Manager.DestroyEntity(bullet);
                var returning = scene.Bullet(3);
                var projectile = scene.Projectile(returning);
                projectile.Source = target;
                scene.Manager.SetComponentData(returning, projectile);
                scene.Tick(1);
                Check(scene.Manager.Exists(returning) && scene.Projectile(returning).Direction.x < 0,
                    "Returning shot passed through its own source building.");
                scene.Manager.DestroyEntity(returning);

                var outgoing = scene.Bullet(3, new float2(2, 0.5f));
                projectile = scene.Projectile(outgoing);
                projectile.Source = target;
                scene.Manager.SetComponentData(outgoing, projectile);
                scene.Tick(1);
                Check(scene.Manager.Exists(outgoing) && scene.Projectile(outgoing).Direction.x > 0,
                    "New shot could not leave its own building.");
            }
        }
    }

    private static void CheckFigureVelocity()
    {
        foreach (var color in new[] { AffiliationColor.Neutral, AffiliationColor.Red, AffiliationColor.Blue })
        foreach (float impulse in new[] { 0f, 1f })
        using (var scene = new Scene(2))
        {
            scene.Manager.SetComponentData(scene.Match, new MatchState { Running = true, ProjectileMaxBounces = 5, ProjectileFigureImpulse = impulse });
            scene.Figure(color, color == AffiliationColor.Blue ? 10 : 0, color == AffiliationColor.Red ? 10 : 0);
            var target = scene.Targets[0];
            var initial = new PhysicsVelocity { Linear = new float3(0, 2, 0), Angular = new float3(0, 0, 3) };
            scene.Manager.SetComponentData(target, initial);
            scene.Bullet(3);
            scene.Tick(1);
            var velocity = scene.Manager.GetComponentData<PhysicsVelocity>(target);
            var expected = initial.Linear + new float3(impulse / 50, 0, 0);
            Check(math.distancesq(velocity.Linear, expected) < 0.000001f && velocity.Angular.Equals(initial.Angular),
                "The figure did not receive the configured impulse in the projectile direction.");
        }
    }

    private sealed class Scene : IDisposable
    {
        public readonly World World = new World("Projectile reflection checks");
        public EntityManager Manager => World.EntityManager;
        public readonly Entity[] Targets;
        public readonly Entity Match;
        private readonly Dictionary<int2, Entity> cells = new();
        private PhysicsWorld physics;
        private readonly BlobAssetReference<Unity.Physics.Collider> collider;
        private double time;

        public Scene(params float[] positions)
        {
            Match = Manager.CreateEntity(typeof(MatchState));
            Manager.SetComponentData(Match, new MatchState { Running = true, ProjectileMaxBounces = 5 });
            for (int x = -64; x < 64; x++) SetCell(x, 0, TerritoryOwner.Blue);
            Targets = new Entity[positions.Length];
            collider = Unity.Physics.SphereCollider.Create(new SphereGeometry { Radius = 0.25f }, CollisionFilter.Default);
            physics = new PhysicsWorld(positions.Length, 0, 0);
            var bodies = physics.StaticBodies;
            for (int i = 0; i < positions.Length; i++)
            {
                Targets[i] = Manager.CreateEntity();
                Manager.AddBuffer<ArenaWallTriangle>(Targets[i]);
                bodies[i] = new RigidBody
                {
                    Entity = Targets[i], Collider = collider, Scale = 1,
                    WorldFromBody = new RigidTransform(quaternion.identity, new float3(positions[i], 0.5f, 0))
                };
            }
            physics.CollisionWorld.BuildBroadphase(ref physics, 0.1f, float3.zero);
            var singleton = Manager.CreateEntity(typeof(PhysicsWorldSingleton));
            Manager.SetComponentData(singleton, new PhysicsWorldSingleton { PhysicsWorld = physics });
        }

        public void Figure(AffiliationColor color, int blue, int red)
        {
            Manager.AddComponentData(Targets[0], new WorldObject { Type = WorldObjectType.Wall });
            Manager.AddComponentData(Targets[0], new ColorAffiliation { Color = color });
            Manager.AddComponentData(Targets[0], new WallPaint { Capacity = 10, Blue = blue, Red = red });
            Manager.AddComponentData(Targets[0], new PhysicsVelocity());
            Manager.AddComponentData(Targets[0], new PhysicsMass { InverseMass = 1f / 50 });
        }

        public void SetCell(int x, int y, TerritoryOwner owner)
        {
            var coordinate = new int2(x, y);
            if (!cells.TryGetValue(coordinate, out var entity))
            {
                entity = Manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
                Manager.SetComponentData(entity, new ArenaCell { Coordinate = coordinate });
                cells.Add(coordinate, entity);
            }
            Manager.SetComponentData(entity, new CellOwner { Value = owner });
        }

        public void BlockCell(int x, bool blocked)
        {
            var coordinate = new int2(x, 0);
            Manager.SetComponentData(cells[coordinate], new ArenaCell { Coordinate = coordinate, OccupiedByBuilding = blocked });
        }

        public TerritoryOwner Owner(int x, int y) => Manager.GetComponentData<CellOwner>(cells[new int2(x, y)]).Value;
        public float2 Position(Entity bullet) => Manager.GetComponentData<LocalTransform>(bullet).Position.xy;
        public PaintProjectile Projectile(Entity bullet) => Manager.GetComponentData<PaintProjectile>(bullet);

        public Entity Bullet(float speed, float2? position = null, float2? direction = null, int strength = 1,
            AffiliationColor color = AffiliationColor.Blue, int radius = 0)
        {
            var entity = Manager.CreateEntity(typeof(PaintProjectile), typeof(LocalTransform), typeof(ColorAffiliation));
            Manager.SetComponentData(entity, new PaintProjectile
            {
                Direction = direction ?? new float2(1, 0), Speed = speed, WallStrength = strength, PaintRadius = radius
            });
            Manager.SetComponentData(entity, LocalTransform.FromPosition(new float3(position ?? new float2(0.5f), -0.3f)));
            Manager.SetComponentData(entity, new ColorAffiliation { Color = color });
            return entity;
        }

        public void Tick(float delta)
        {
            time += delta;
            World.SetTime(new TimeData(time, delta));
            World.GetOrCreateSystemManaged<PaintProjectileSystem>().Update();
        }

        public void Dispose() { World.Dispose(); physics.Dispose(); collider.Dispose(); }
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }
}

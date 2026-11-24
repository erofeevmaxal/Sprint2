using System;
using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Walls;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;

public static class ProjectilePhysicsChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        CheckGround();
        CheckReflections();
        CheckFigures();
        CheckBuildings();
        CheckFigureImpulse();
        return "PASS: unlimited flight; first foreign/neutral cell and exact negative boundary; fast diagonal trace; perimeter, friendly figures and friendly buildings reflect; foreign/neutral buildings absorb; multiple same-tick bounces and post-bounce enemy ground; mirror angle; neutral/enemy absorption fills bars and pushes figures; capturing shot pushes, next friendly shot reflects without pushing; impulse follows flight direction, accumulates and respects mass; match-end cleanup.";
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
            var bullet = scene.Bullet(100);
            scene.Tick(1);
            Check(scene.Manager.Exists(bullet) && math.abs(scene.Position(bullet).x) <= 1.751f &&
                math.abs(math.length(scene.Projectile(bullet).Direction) - 1) < 0.001f,
                "Repeated reflections escaped the arena or consumed a ricochet limit.");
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
        using (var scene = new Scene(2))
        {
            scene.Figure(AffiliationColor.Blue, 7, 3);
            var bullet = scene.Bullet(3);
            scene.Tick(1);
            var paint = scene.Manager.GetComponentData<WallPaint>(scene.Targets[0]);
            Check(scene.Manager.Exists(bullet) && scene.Projectile(bullet).Direction.x < 0 && paint.Blue == 7 && paint.Red == 3,
                "Friendly figure absorbed paint instead of reflecting.");
        }
        foreach (var color in new[] { AffiliationColor.Neutral, AffiliationColor.Red })
        using (var scene = new Scene(2))
        {
            scene.Figure(color, 0, color == AffiliationColor.Red ? 10 : 0);
            scene.SetCell(4, 0, TerritoryOwner.Red);
            var bullet = scene.Bullet(10, strength: 2);
            scene.Tick(1);
            var paint = scene.Manager.GetComponentData<WallPaint>(scene.Targets[0]);
            Check(!scene.Manager.Exists(bullet) && paint.Blue == 2 &&
                paint.Red == (color == AffiliationColor.Red ? 8 : 0) && scene.Owner(4, 0) == TerritoryOwner.Red,
                "Foreign figure failed to absorb/fill its bar, or the projectile passed through.");
        }
        using (var scene = new Scene(2))
        {
            scene.Figure(AffiliationColor.Neutral, 6, 4);
            var capturing = scene.Bullet(3);
            scene.Tick(1);
            Check(!scene.Manager.Exists(capturing) &&
                scene.Manager.GetComponentData<ColorAffiliation>(scene.Targets[0]).Color == AffiliationColor.Blue,
                "Capturing projectile bounced instead of being absorbed.");
            var friendly = scene.Bullet(3);
            scene.Tick(1);
            Check(scene.Manager.Exists(friendly) && scene.Manager.GetComponentData<WallPaint>(scene.Targets[0]).Blue == 7,
                "The next projectile ignored the figure's new owner.");
        }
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

    private static void CheckFigureImpulse()
    {
        foreach (var color in new[] { AffiliationColor.Neutral, AffiliationColor.Red, AffiliationColor.Blue })
        using (var scene = new Scene(2))
        {
            scene.Figure(color, color == AffiliationColor.Blue ? 10 : 0, color == AffiliationColor.Red ? 10 : 0);
            var target = scene.Targets[0];
            var initial = new PhysicsVelocity { Linear = new float3(0, 2, 0), Angular = new float3(0, 0, 3) };
            scene.Manager.SetComponentData(target, initial);
            var bullet = scene.Bullet(3);
            scene.Tick(1);
            var velocity = scene.Manager.GetComponentData<PhysicsVelocity>(target);
            Check(math.abs(velocity.Linear.x - (color == AffiliationColor.Blue ? 0 : 1.5f)) < 0.001f &&
                velocity.Linear.y == 2 && velocity.Linear.z == 0 && velocity.Angular.Equals(initial.Angular),
                "Wrong impulse or friendly reflection pushed the figure.");
        }
        using (var scene = new Scene(2))
        {
            scene.Figure(AffiliationColor.Red, 0, 10);
            var target = scene.Targets[0];
            scene.Manager.SetComponentData(target, new PhysicsMass { InverseMass = 1f / 100 });
            scene.Bullet(3);
            scene.Bullet(3);
            scene.Tick(1);
            Check(math.abs(scene.Manager.GetComponentData<PhysicsVelocity>(target).Linear.x - 1.5f) < 0.001f,
                "Multiple impacts did not accumulate or respect figure mass.");
        }
        using (var scene = new Scene(2))
        {
            scene.Figure(AffiliationColor.Neutral, 6, 4);
            var target = scene.Targets[0];
            scene.Bullet(3, new float2(3.5f, 0.5f), new float2(-1, 0));
            scene.Tick(1);
            Check(scene.Manager.GetComponentData<ColorAffiliation>(target).Color == AffiliationColor.Blue &&
                scene.Manager.GetComponentData<PhysicsVelocity>(target).Linear.x < -1.49f,
                "Capturing shot did not push in its own flight direction.");
            scene.Bullet(3);
            scene.Tick(1);
            Check(scene.Manager.GetComponentData<PhysicsVelocity>(target).Linear.x < -1.49f,
                "Friendly shot added impulse after capture.");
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
            Manager.SetComponentData(Match, new MatchState { Running = true });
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

        public TerritoryOwner Owner(int x, int y) => Manager.GetComponentData<CellOwner>(cells[new int2(x, y)]).Value;
        public float2 Position(Entity bullet) => Manager.GetComponentData<LocalTransform>(bullet).Position.xy;
        public PaintProjectile Projectile(Entity bullet) => Manager.GetComponentData<PaintProjectile>(bullet);

        public Entity Bullet(float speed, float2? position = null, float2? direction = null, int strength = 1)
        {
            var entity = Manager.CreateEntity(typeof(PaintProjectile), typeof(LocalTransform), typeof(ColorAffiliation));
            Manager.SetComponentData(entity, new PaintProjectile
            {
                Direction = direction ?? new float2(1, 0), Speed = speed, WallStrength = strength
            });
            Manager.SetComponentData(entity, LocalTransform.FromPosition(new float3(position ?? new float2(0.5f), -0.3f)));
            Manager.SetComponentData(entity, new ColorAffiliation { Color = AffiliationColor.Blue });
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

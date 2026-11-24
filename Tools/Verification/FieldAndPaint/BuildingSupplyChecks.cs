using System;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.WorldObjects.Cannon;
using Sprint2.WorldObjects.Discs;
using Sprint2.WorldObjects.LaserCannon;
using Sprint2.WorldObjects.Mortar;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Selection;
using Sprint2.WorldObjects.Walls;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;

public static class BuildingSupplyChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        using var world = new World("Buildings without supply");
        var manager = world.EntityManager;
        var physics = new PhysicsWorld(0, 0, 0);
        try
        {
            var singleton = manager.CreateEntity(typeof(PhysicsWorldSingleton));
            manager.SetComponentData(singleton, new PhysicsWorldSingleton { PhysicsWorld = physics });
            var match = manager.CreateEntity(typeof(MatchState));
            manager.SetComponentData(match, new MatchState { Running = true });
            manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));

            Entity Gun()
            {
                var gun = manager.CreateEntity(typeof(LocalTransform), typeof(ColorAffiliation));
                manager.SetComponentData(gun, LocalTransform.Identity);
                manager.SetComponentData(gun, new ColorAffiliation { Color = AffiliationColor.Blue });
                return gun;
            }

            var beam = manager.CreateEntity(typeof(Prefab), typeof(LaserBeam), typeof(LocalTransform),
                typeof(PostTransformMatrix), typeof(ColorAffiliation));
            manager.SetComponentData(beam, new LaserBeam { TimeLeft = 0.1f });
            var laser = Gun();
            manager.AddComponentData(laser, new LaserLauncher { BeamPrefab = beam, Range = 10, Interval = 1 });

            var shell = manager.CreateEntity(typeof(Prefab), typeof(MortarShell), typeof(LocalTransform), typeof(ColorAffiliation));
            var mortar = Gun();
            manager.AddComponentData(mortar, new MortarLauncher
            {
                ShellPrefab = shell, MinimumRange = 5, MaximumRange = 6, FlightTime = 1, Interval = 1
            });

            var figure = manager.CreateEntity(typeof(Prefab), typeof(Wall), typeof(WallPaint), typeof(PhysicsMass),
                typeof(PhysicsVelocity), typeof(LocalTransform), typeof(ColorAffiliation), typeof(ObjectReferenceId));
            manager.SetComponentData(figure, LocalTransform.Identity);
            manager.SetComponentData(figure, new WallPaint { Capacity = 10 });
            manager.SetComponentData(figure, PhysicsMass.CreateDynamic(MassProperties.UnitSphere, 50));
            var disc = Gun();
            manager.AddComponentData(disc, new DiscLauncher { FigurePrefab = figure, Interval = 1, Impulse = 600 });

            var cannon = Gun();
            var turret = manager.CreateEntity(typeof(LocalTransform));
            var barrel = manager.CreateEntity(typeof(LocalTransform));
            manager.SetComponentData(turret, LocalTransform.Identity);
            manager.SetComponentData(barrel, LocalTransform.Identity);
            var drop = manager.CreateEntity(typeof(Prefab), typeof(LocalTransform));
            manager.AddComponentData(cannon, new CannonLauncher
            {
                PaintDrop = drop, Turret = turret, Barrel = barrel, Owner = AffiliationColor.Blue,
                Enabled = true, BurstSize = 3,
                ShotInterval = 0.1f, BurstInterval = 1
            });

            for (int i = 0; i < 4; i++)
            {
                world.SetTime(new TimeData(i * 2, 2));
                world.GetOrCreateSystemManaged<LaserFireSystem>().Update();
                world.GetOrCreateSystemManaged<MortarFireSystem>().Update();
                world.GetOrCreateSystemManaged<DiscFireSystem>().Update();
                world.GetOrCreateSystemManaged<CannonFireSystem>().Update();
                Check(manager.GetComponentData<LaserLauncher>(laser).Delay > 0, "Laser failed without supply.");
                Check(manager.GetComponentData<MortarLauncher>(mortar).Delay > 0, "Mortar failed without supply.");
            }

            using var bullets = manager.CreateEntityQuery(typeof(PaintProjectile));
            using var discs = manager.CreateEntityQuery(typeof(Wall));
            using var sources = manager.CreateEntityQuery(typeof(PaintSource));
            Check(bullets.CalculateEntityCount() == 4, "Cannon did not repeatedly fire without supply.");
            using (var emitted = bullets.ToEntityArray(Unity.Collections.Allocator.Temp))
                foreach (var bullet in emitted)
                    Check(math.abs(manager.GetComponentData<LocalTransform>(bullet).Scale - 0.5f) < 0.00001f,
                        "Cannon bullet was not doubled in size.");
            Check(discs.CalculateEntityCount() == 4, "Disc launcher did not repeatedly fire without supply.");
            Check(sources.IsEmptyIgnoreFilter, "Fixture unexpectedly contained a source.");
        }
        finally { physics.Dispose(); }
        return "PASS: cannon, laser, mortar and disc launcher repeatedly fire with no sources and no connected territory; cooldowns retained.";
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }
}

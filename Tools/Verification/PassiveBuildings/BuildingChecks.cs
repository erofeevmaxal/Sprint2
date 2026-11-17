using System;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Match;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Discs;
using Sprint2.WorldObjects.LaserCannon;
using Sprint2.WorldObjects.Mortar;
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

public static class BuildingChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only.");
        CheckLaser();
        CheckMortar();
        CheckDisc();
        CheckGenerator();
        return "Passed: laser passes own cells, stops/paints first neutral then enemy cell, charges source, cooldown and neutral ownership; mortar flies over ground and paints a circular impact only on landing; disc is an ordinary fully painted physics wall with launch impulse and unique object ID; generator works with blocked centre through captured zone and regenerates paint. No Play Mode or physics simulation.";
    }

    static void CheckLaser()
    {
        using var fixture = new Fixture();
        var m = fixture.Manager;
        var beam = m.CreateEntity(typeof(Prefab), typeof(LaserBeam), typeof(LocalTransform),
            typeof(PostTransformMatrix), typeof(ColorAffiliation));
        m.SetComponentData(beam, new LaserBeam { TimeLeft = 0.12f });
        var gun = fixture.Building();
        m.AddComponentData(gun, new LaserLauncher { BeamPrefab = beam, Range = 10, Interval = 0.35f, PaintCost = 3, MuzzleDistance = 1 });
        fixture.SetCell(3, 0, TerritoryOwner.Neutral);
        fixture.SetCell(4, 0, TerritoryOwner.Red);
        var physics = new PhysicsWorld(0, 0, 0);
        try
        {
            var singleton = m.CreateEntity(typeof(PhysicsWorldSingleton));
            m.SetComponentData(singleton, new PhysicsWorldSingleton { PhysicsWorld = physics });
            var system = fixture.World.GetOrCreateSystemManaged<LaserFireSystem>();
            fixture.Time(0.1); system.Update();
            Check(fixture.Owner(3, 0) == TerritoryOwner.Blue && fixture.Owner(4, 0) == TerritoryOwner.Red,
                "Laser skipped neutral cell or painted through it.");
            Check(m.GetComponentData<PaintSource>(fixture.Source).Amount == 97, "Laser source cost is wrong.");
            fixture.Time(0.2); system.Update();
            Check(fixture.Owner(4, 0) == TerritoryOwner.Red, "Laser ignored cooldown.");
            fixture.Time(0.6, 0.4f); system.Update();
            Check(fixture.Owner(4, 0) == TerritoryOwner.Blue, "Laser failed to pass own cells and stop on enemy paint.");
            m.SetComponentData(gun, new ColorAffiliation { Color = AffiliationColor.Neutral });
            fixture.Time(1.6, 1); system.Update();
            Check(m.GetComponentData<PaintSource>(fixture.Source).Amount == 94, "Neutral laser spent paint.");
        }
        finally { physics.Dispose(); }
    }

    static void CheckMortar()
    {
        using var fixture = new Fixture();
        var m = fixture.Manager;
        var prefab = m.CreateEntity(typeof(Prefab), typeof(MortarShell), typeof(LocalTransform), typeof(ColorAffiliation));
        var gun = fixture.Building();
        m.AddComponentData(gun, new MortarLauncher
        {
            ShellPrefab = prefab, MinimumRange = 5, MaximumRange = 5, Radius = 1.5f,
            Interval = 3, PaintCost = 10, FlightTime = 1, ArcHeight = 3
        });
        var system = fixture.World.GetOrCreateSystemManaged<MortarFireSystem>();
        fixture.Time(0.1); system.Update();
        Entity shell;
        float2 target;
        using (var query = m.CreateEntityQuery(typeof(MortarShell)))
        {
            Check(query.CalculateEntityCount() == 1, "Mortar did not launch a shell.");
            shell = query.GetSingletonEntity();
            target = m.GetComponentData<MortarShell>(shell).Target;
        }
        var targetCell = CellCoordinates.FromPosition(target);
        Check(fixture.Owner(targetCell.x, targetCell.y) == TerritoryOwner.Neutral, "Mortar painted before landing.");
        fixture.Time(0.6, 0.5f); system.Update();
        Check(m.Exists(shell) && m.GetComponentData<LocalTransform>(shell).Position.z < -1,
            "Mortar shell has no visible arc.");
        fixture.Time(1.1, 0.5f); system.Update();
        Check(!m.Exists(shell) && fixture.Owner(targetCell.x, targetCell.y) == TerritoryOwner.Blue,
            "Mortar did not paint on landing.");
        int count = 0;
        foreach (var cell in fixture.Cells)
        {
            var coordinate = cell.Key;
            if (coordinate.x < 3 || fixture.Owner(coordinate.x, coordinate.y) != TerritoryOwner.Blue) continue;
            count++;
            Check(math.distance(CellCoordinates.Center(coordinate), target) <= 1.5f, "Mortar painted outside blast radius.");
        }
        Check(count >= 4 && m.GetComponentData<PaintSource>(fixture.Source).Amount == 90, "Mortar radius/cost is wrong.");
    }

    static void CheckDisc()
    {
        using var fixture = new Fixture();
        var m = fixture.Manager;
        var prefab = m.CreateEntity(typeof(Prefab), typeof(Wall), typeof(WallPaint), typeof(PhysicsMass),
            typeof(PhysicsVelocity), typeof(LocalTransform), typeof(ColorAffiliation), typeof(ObjectReferenceId));
        m.SetComponentData(prefab, LocalTransform.FromScale(0.5f));
        m.SetComponentData(prefab, new WallPaint { Capacity = 10 });
        m.SetComponentData(prefab, PhysicsMass.CreateDynamic(MassProperties.UnitSphere, 50));
        var gun = fixture.Building();
        m.AddComponentData(gun, new DiscLauncher { FigurePrefab = prefab, Interval = 4, PaintCost = 12, Impulse = 600, MuzzleDistance = 2 });
        var system = fixture.World.GetOrCreateSystemManaged<DiscFireSystem>();
        fixture.Time(0.1); system.Update();
        using var query = m.CreateEntityQuery(typeof(Wall), typeof(WallPaint), typeof(ObjectReferenceId));
        Check(query.CalculateEntityCount() == 1, "Disc is not an ordinary wall prefab instance.");
        var disc = query.GetSingletonEntity();
        Check(m.GetComponentData<WallPaint>(disc).Blue == 10 && m.GetComponentData<WallPaint>(disc).Red == 0,
            "Disc colour and stored paint disagree.");
        Check(m.GetComponentData<PhysicsVelocity>(disc).Linear.x > 11.99f &&
            m.GetComponentData<ObjectReferenceId>(disc).Value >= 1000000, "Disc impulse or object ID is missing.");
        Check(m.GetComponentData<PaintSource>(fixture.Source).Amount == 88, "Disc source cost is wrong.");
        fixture.Time(4.2, 4.1f); system.Update();
        using var ids = query.ToComponentDataArray<ObjectReferenceId>(Allocator.Temp);
        Check(ids.Length == 2 && ids[0].Value != ids[1].Value, "Disc IDs are duplicated.");
    }

    static void CheckGenerator()
    {
        using var fixture = new Fixture();
        var m = fixture.Manager;
        // The generator's own building cell is blocked; its painted capture zone supplies the network.
        var centre = fixture.Cells[new int2(0, 0)];
        m.SetComponentData(centre, new ArenaCell { Coordinate = new int2(0, 0), OccupiedByBuilding = true });
        var point = m.CreateEntity(typeof(SpawnPoint), typeof(BuildingZone));
        m.SetComponentData(point, new SpawnPoint { SpawnedEntity = fixture.Source, Type = WorldObjectType.Building });
        m.SetComponentData(point, new BuildingZone { Minimum = new int2(-1, -1), SideCells = 4 });
        var robot = m.CreateEntity(typeof(RobotPaint), typeof(LocalTransform), typeof(ColorAffiliation));
        m.SetComponentData(robot, new RobotPaint { Capacity = 20 });
        m.SetComponentData(robot, LocalTransform.FromPosition(new float3(2.5f, 0.5f, 0)));
        m.SetComponentData(robot, new ColorAffiliation { Color = AffiliationColor.Blue });
        Check(RobotPaintTransfer.FindSource(m, robot) == fixture.Source && RobotPaintTransfer.Take(m, robot, 10),
            "Generator is unreachable because its centre is occupied.");
        var supply = m.GetComponentData<PaintSource>(fixture.Source);
        supply.RefillPerSecond = 0.3f;
        m.SetComponentData(fixture.Source, supply);
        fixture.Time(1, 1);
        fixture.World.GetOrCreateSystemManaged<PaintRefillSystem>().Update();
        Check(math.abs(m.GetComponentData<PaintSource>(fixture.Source).Amount - 90.3f) < 0.001f,
            "Generator did not regenerate.");
    }

    sealed class Fixture : IDisposable
    {
        public readonly World World = new World("Building Edit Mode");
        public EntityManager Manager => World.EntityManager;
        public readonly System.Collections.Generic.Dictionary<int2, Entity> Cells = new System.Collections.Generic.Dictionary<int2, Entity>();
        public readonly Entity Source;

        public Fixture()
        {
            var m = Manager;
            var match = m.CreateEntity(typeof(MatchState));
            m.SetComponentData(match, new MatchState { Running = true });
            for (int y = -8; y <= 8; y++)
            for (int x = -3; x <= 20; x++)
            {
                var cell = m.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
                var coordinate = new int2(x, y);
                Cells[coordinate] = cell;
                m.SetComponentData(cell, new ArenaCell { Coordinate = coordinate });
                m.SetComponentData(cell, new CellOwner { Value = x < 3 ? TerritoryOwner.Blue : TerritoryOwner.Neutral });
            }
            Source = m.CreateEntity(typeof(PaintSource), typeof(LocalTransform), typeof(ColorAffiliation));
            m.SetComponentData(Source, new PaintSource { Amount = 100, Capacity = 100 });
            m.SetComponentData(Source, LocalTransform.FromPosition(new float3(0.5f, 0.5f, 0)));
            m.SetComponentData(Source, new ColorAffiliation { Color = AffiliationColor.Blue });
        }

        public Entity Building()
        {
            var gun = Manager.CreateEntity(typeof(LocalTransform), typeof(ColorAffiliation));
            Manager.SetComponentData(gun, LocalTransform.FromPositionRotation(new float3(0.5f, 0.5f, 0), quaternion.RotateZ(math.PI * 0.5f)));
            Manager.SetComponentData(gun, new ColorAffiliation { Color = AffiliationColor.Blue });
            return gun;
        }

        public void SetCell(int x, int y, TerritoryOwner owner) => Manager.SetComponentData(Cells[new int2(x, y)], new CellOwner { Value = owner });
        public TerritoryOwner Owner(int x, int y) => Manager.GetComponentData<CellOwner>(Cells[new int2(x, y)]).Value;
        public void Time(double time, float dt = 0.1f) => World.SetTime(new TimeData(time, dt));
        public void Dispose() => World.Dispose();
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

using System;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.WorldObjects.Walls;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;

public static class WallTrailChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only.");
        using var world = new World("Wall ground paint checks");
        var manager = world.EntityManager;
        Entity Cell(int x)
        {
            var cell = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
            manager.SetComponentData(cell, new ArenaCell { Coordinate = new int2(x, 0) });
            manager.SetComponentData(cell, new CellOwner { Value = TerritoryOwner.Blue });
            return cell;
        }
        var cells = new[] { Cell(0), Cell(1), Cell(2) };
        var wall = manager.CreateEntity(typeof(Wall), typeof(ColorAffiliation), typeof(LocalTransform), typeof(PhysicsVelocity));
        manager.SetComponentData(wall, new ColorAffiliation { Color = AffiliationColor.Red });
        manager.SetComponentData(wall, LocalTransform.FromPosition(new float3(0.5f, 0.5f, 0)));
        var shape = manager.AddBuffer<WallShapeTriangle>(wall);
        shape.Add(new WallShapeTriangle { A = new float2(-0.4f), B = new float2(0.4f, -0.4f), C = new float2(0.4f) });
        shape.Add(new WallShapeTriangle { A = new float2(-0.4f), B = new float2(0.4f), C = new float2(-0.4f, 0.4f) });
        manager.AddBuffer<ArenaWallTriangle>(wall).ResizeUninitialized(2);
        var geometry = world.GetOrCreateSystemManaged<WallGeometrySystem>();
        var paint = world.GetOrCreateSystemManaged<WallPaintSystem>();
        void Tick() { geometry.Update(); paint.Update(); }
        TerritoryOwner Owner(int index) => manager.GetComponentData<CellOwner>(cells[index]).Value;
        void SetOwner(int index, TerritoryOwner value) => manager.SetComponentData(cells[index], new CellOwner { Value = value });

        Tick();
        Tick();
        Check(Owner(0) == TerritoryOwner.Blue, "Stationary figure painted at initialization.");
        var pose = manager.GetComponentData<LocalTransform>(wall);
        pose.Position.x += 1;
        manager.SetComponentData(wall, pose);
        Tick();
        Check(Owner(1) == TerritoryOwner.Red && Owner(0) == TerritoryOwner.Blue, "Moving figure failed to paint its new footprint.");

        SetOwner(1, TerritoryOwner.Blue);
        for (int i = 0; i < 10; i++) Tick();
        Check(Owner(1) == TerritoryOwner.Blue, "Stopped enemy figure erased painted ground.");
        pose.Rotation = quaternion.RotateZ(math.PI * 0.5f);
        manager.SetComponentData(wall, pose);
        Tick();
        Check(Owner(1) == TerritoryOwner.Red, "Rotating figure did not paint its moving footprint.");

        manager.SetComponentData(wall, new ColorAffiliation { Color = AffiliationColor.Blue });
        Tick();
        Check(Owner(1) == TerritoryOwner.Red, "Changing owner repainted a stationary figure's footprint.");
        pose.Position.x -= 1;
        manager.SetComponentData(wall, pose);
        SetOwner(0, TerritoryOwner.Red);
        Tick();
        Check(Owner(0) == TerritoryOwner.Blue, "Captured figure did not paint in its new colour when moved.");
        manager.SetComponentData(wall, new ColorAffiliation { Color = AffiliationColor.Neutral });
        pose.Position.x = 2.5f;
        manager.SetComponentData(wall, pose);
        Tick();
        Check(Owner(2) == TerritoryOwner.Blue, "Neutral moving figure repainted ground.");

        return "PASS: initial and stopped figures do not repaint ground; translation/rotation paint; owner changes wait for movement; neutral figures leave paint intact.";
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }
}

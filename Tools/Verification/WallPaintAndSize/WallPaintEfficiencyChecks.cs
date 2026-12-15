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

public static class WallPaintEfficiencyChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only.");
        using var world = new World("Block paint trail");
        var manager = world.EntityManager;
        var block = manager.CreateEntity(typeof(Wall), typeof(WallPaint), typeof(ColorAffiliation),
            typeof(LocalTransform), typeof(PhysicsVelocity));
        manager.SetComponentData(block, new WallPaint { Capacity = 10, Blue = 1 });
        manager.SetComponentData(block, new ColorAffiliation { Color = AffiliationColor.Blue });
        manager.AddBuffer<WallShapeTriangle>(block).Add(new WallShapeTriangle
        {
            A = new float2(-0.4f), B = new float2(0.4f, -0.4f), C = new float2(0.4f)
        });
        manager.AddBuffer<ArenaWallTriangle>(block).ResizeUninitialized(1);

        var cells = new Entity[65];
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
            manager.SetComponentData(cells[i], new ArenaCell { Coordinate = new int2(i, 0) });
            manager.SetComponentData(cells[i], new CellOwner { Value = TerritoryOwner.Red });
        }

        var geometry = world.GetOrCreateSystemManaged<WallGeometrySystem>();
        var trail = world.GetOrCreateSystemManaged<WallPaintSystem>();
        void Move(int x)
        {
            manager.SetComponentData(block, LocalTransform.FromPosition(new float3(x + 0.5f, 0.5f, 0)));
            geometry.Update();
            trail.Update();
        }
        TerritoryOwner Owner(int i) => manager.GetComponentData<CellOwner>(cells[i]).Value;
        WallPaint Charge() => manager.GetComponentData<WallPaint>(block);
        void Paint(AffiliationColor color)
        {
            var paint = Charge();
            var owner = paint.Add(color);
            manager.SetComponentData(block, new ColorAffiliation { Color = owner });
            manager.SetComponentData(block, paint);
        }

        Move(0);
        Move(0);
        Check(Owner(0) == TerritoryOwner.Red, "Stationary block painted its starting cell.");
        for (int i = 1; i < cells.Length; i++)
        {
            Move(i);
            Check(Owner(i) == TerritoryOwner.Blue && Charge().Blue == 1, "Blue trail lost charge.");
        }

        Paint(AffiliationColor.Red);
        Move(63);
        Check(Charge().Color == AffiliationColor.Neutral && Owner(63) == TerritoryOwner.Blue, "Neutral block painted.");
        Paint(AffiliationColor.Red);
        Move(63);
        Check(Owner(63) == TerritoryOwner.Blue, "Capture repainted stationary ground.");
        for (int i = 62; i >= 1; i--)
        {
            Move(i);
            Check(Owner(i) == TerritoryOwner.Red && Charge().Red == 1, "Red trail lost charge.");
        }
        return "PASS: one unit per team survives 126 repainted cells, neutralization, capture and stationary checks.";
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

using System;
using System.Collections.Generic;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.WorldObjects.MovablePOI;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Selection;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

public static class PainterLogicChecks
{
    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        using var world = new World("Painter isolated logic");
        world.SetTime(new TimeData(1, 0.1f));
        var manager = world.EntityManager;
        var cellEntities = new Entity[5];
        for (int x = 0; x < 5; x++)
        {
            cellEntities[x] = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
            manager.SetComponentData(cellEntities[x], new ArenaCell { Coordinate = new int2(x, 0) });
            manager.SetComponentData(cellEntities[x], new CellOwner { Value = x < 3 ? TerritoryOwner.Blue : TerritoryOwner.Neutral });
        }
        Entity source = Body(manager, 1, new float3(0.5f, 0.5f, 0), AffiliationColor.Blue);
        manager.AddComponentData(source, new PaintSource { Amount = 10, Initial = 10, Capacity = 100, RefillPerSecond = 5 });
        Entity painter = Body(manager, 2, new float3(3.5f, 0.5f, 0), AffiliationColor.Blue);
        manager.AddComponentData(painter, new MovablePainter { PaintInterval = 0.1f, PaintCost = 1, CommandRadius = 3, MaximumImpulse = 10 });
        manager.AddComponent<PhysicsVelocity>(painter);
        var paint = world.GetOrCreateSystemManaged<MovablePaintSystem>();
        paint.Update();
        Check(manager.GetComponentData<CellOwner>(cellEntities[3]).Value == TerritoryOwner.Blue, "Connected painter did not extend trail.");
        Check(manager.GetComponentData<PaintSource>(source).Amount == 9, "Paint cost mismatch.");
        paint.Update();
        Check(manager.GetComponentData<PaintSource>(source).Amount == 9, "Own cell consumed paint.");
        manager.SetComponentData(painter, LocalTransform.FromPosition(new float3(4.5f, 0.5f, 0)));
        manager.SetComponentData(cellEntities[2], new CellOwner { Value = TerritoryOwner.Neutral });
        paint.Update();
        Check(manager.GetComponentData<CellOwner>(cellEntities[4]).Value == TerritoryOwner.Neutral, "Disconnected painter painted.");
        manager.SetComponentData(cellEntities[2], new CellOwner { Value = TerritoryOwner.Blue });
        var supply = manager.GetComponentData<PaintSource>(source);
        supply.Amount = 0;
        manager.SetComponentData(source, supply);
        paint.Update();
        Check(manager.GetComponentData<CellOwner>(cellEntities[4]).Value == TerritoryOwner.Neutral, "Empty source painted.");
        world.GetOrCreateSystemManaged<PaintRefillSystem>().Update();
        Check(math.abs(manager.GetComponentData<PaintSource>(source).Amount - 0.5f) < 0.001f, "Refill mismatch.");

        manager.SetComponentData(cellEntities[4], new CellOwner { Value = TerritoryOwner.Red });
        world.GetOrCreateSystemManaged<MovableOwnershipSystem>().Update();
        Check(manager.GetComponentData<ColorAffiliation>(painter).Color == AffiliationColor.Red, "Enemy cell did not change color.");
        manager.SetComponentData(cellEntities[4], new CellOwner { Value = TerritoryOwner.Neutral });
        world.GetOrCreateSystemManaged<MovableOwnershipSystem>().Update();
        Check(manager.GetComponentData<ColorAffiliation>(painter).Color == AffiliationColor.Red, "Neutral cell erased color.");

        Entity robot = Body(manager, 10000, new float3(3.5f, 0.5f, 0), AffiliationColor.Blue);
        var execution = new ProgramExecution();
        var context = new ObjectProgramContext(manager, robot, execution);
        var target = new ObjectExpression("target", ObjectQuery.Reference, 2);
        var launch = new LaunchObjectCommand("launch", target, new LiteralExpression<int>("angle", 90), new LiteralExpression<int>("force", 100));
        ObjectCommandActions.Launch(manager, robot, launch, context, execution);
        Check(math.length(manager.GetComponentData<PhysicsVelocity>(painter).Linear) == 0, "Enemy accepted command.");
        manager.SetComponentData(painter, new ColorAffiliation { Color = AffiliationColor.Neutral });
        ObjectCommandActions.Launch(manager, robot, launch, context, execution);
        Check(math.distance(manager.GetComponentData<PhysicsVelocity>(painter).Linear, new float3(10, 0, 0)) < 0.001f, "Absolute 90 degree impulse mismatch.");
        ObjectCommandActions.Launch(manager, robot, launch, context, execution);
        Check(math.distance(manager.GetComponentData<PhysicsVelocity>(painter).Linear, new float3(20, 0, 0)) < 0.001f, "Impulses did not add.");
        manager.SetComponentData(robot, LocalTransform.FromPosition(new float3(-10, 0, 0)));
        ObjectCommandActions.Launch(manager, robot, launch, context, execution);
        Check(math.abs(manager.GetComponentData<PhysicsVelocity>(painter).Linear.x - 20) < 0.001f, "Out-of-range command was accepted.");
        ObjectCommandActions.Assign(new VariableCommand("create", "circle", "Entity", target), context, execution);
        Check(context.Resolve(new ObjectExpression("get", ObjectQuery.Variable, variable: "circle")) == painter, "Object variable lost reference.");
        manager.SetComponentData(painter, LocalTransform.FromPosition(new float3(7, 2, 0)));
        var position = (PositionValue)context.Evaluate(new PositionExpression("position", new ObjectExpression("get", ObjectQuery.Variable, variable: "circle")));
        Check(position.X == 7 && position.Y == 2, "Reference did not follow movement.");
        var diagonal = new Dictionary<int2, TerritoryOwner> { [new int2(0, 0)] = TerritoryOwner.Blue, [new int2(1, 1)] = TerritoryOwner.Blue };
        var sources = new Dictionary<int2, List<Entity>> { [new int2(0, 0)] = new List<Entity> { source } };
        Check(PaintConnection.FindSource(new int2(1, 1), TerritoryOwner.Blue, diagonal, sources) == Entity.Null, "Diagonal cells connected.");
        return "PASS: connected/empty/disconnected paint, refill, neutral/enemy ownership, impulse angle/addition/radius, object variables and side-only connectivity. No physics or game was started.";
    }

    private static Entity Body(EntityManager manager, int id, float3 position, AffiliationColor color)
    {
        var entity = manager.CreateEntity(typeof(LocalTransform), typeof(ObjectReferenceId), typeof(ColorAffiliation));
        manager.SetComponentData(entity, LocalTransform.FromPosition(position));
        manager.SetComponentData(entity, new ObjectReferenceId { Value = id });
        manager.SetComponentData(entity, new ColorAffiliation { Color = color });
        return entity;
    }

    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
}

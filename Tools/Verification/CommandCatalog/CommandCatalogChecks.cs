using System;
using System.Linq;
using System.Xml.Linq;
using Newtonsoft.Json.Linq;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Equipment;
using Sprint2.Programming;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Selection;
using UBlockly;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

public static class CommandCatalogChecks
{
    public static string Run()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        CheckAssets();
        CheckCompiler();
        CheckSensorsAndResources();
        CheckReplacement();
        return "PASS: catalog prefabs, typed commands, scoped filters, building sensors, limited paint transfer and swapping modules.";
    }

    private static void CheckAssets()
    {
        Blockly.Dispose();
        Blockly.Init();
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Programming/Blocks/toolbox.json");
        var types = JObject.Parse(asset.text)["BlockCategoryList"].SelectMany(category => category["BlockList"]).Values<string>().ToArray();
        foreach (string type in types)
            Require(BlockResMgr.Get().LoadBlockViewPrefab(type) != null, "Missing prefab: " + type);
        Require(!types.Contains("unit_navigate_to_object"), "Standalone path selection is still in the palette.");
        var shell = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        Require(!types.Any(type => type.StartsWith("unit_request_", StringComparison.Ordinal)),
            "Retired request blocks are still in the palette.");
        Require(!shell.GetComponentsInChildren<Transform>(true).Any(item => item.name == "ProgramRequests"),
            "Request controls are still on the arena.");
    }

    private static void CheckCompiler()
    {
        var self = Block("unit_self");
        var point = Block("unit_map_point", Field("POINT", "1.5;2.5|Точка"));
        var flag = Block("unit_bool", Field("VALUE", "TRUE"));
        var area = Block("unit_area_from_points", Input("FIRST", new XElement(point)),
            Input("SECOND", Block("unit_map_point", Field("POINT", "5.5;6.5|Точка"))));

        Require(Compile(Block("unit_chase", Input("ENTITY", new XElement(self)))) is MoveToObjectCommand chase
            && chase.Chase && chase.AvoidObstacles, "Chase does not request navigation.");
        Compile(Block("unit_move_to_point", Input("POSITION", new XElement(point))));
        Compile(Block("unit_flee", Input("POSITION", new XElement(point)), Input("PREDICATE", new XElement(flag))));
        Compile(Block("unit_explore", Input("AREA", area), Input("PREDICATE", new XElement(flag))));
        Require(Compile(Block("unit_wait", Field("SECONDS", "1.25"))) is WaitCommand wait && wait.Seconds == 1.25f,
            "Fractional wait lost.");
        Compile(Block("unit_wait_until", Input("PREDICATE", new XElement(flag))));
        var cases = new XElement("statement", new XAttribute("name", "CASES"),
            Block("unit_case", Input("VALUE", new XElement(flag)),
                new XElement("statement", new XAttribute("name", "BODY"), Block("unit_wait"))));
        Require(Compile(Block("unit_switch", Input("VALUE", new XElement(flag)), cases)) is SwitchCommand choice
            && choice.Cases.Count == 1 && choice.Cases[0].Body.Commands.Count == 1, "Switch failed to compile a case.");
        Require(!BlockProgramCompiler.TryCompile(Document(Declare("candidate", "Object", Block("unit_candidate"))), out _, out _),
            "Candidate leaked outside predicate.");
    }

    private static void CheckSensorsAndResources()
    {
        using var world = new World("Command catalog verification");
        var manager = world.EntityManager;
        var robot = Body(manager, 10, new float2(2.5f, 0.5f), AffiliationColor.Blue);
        manager.AddComponent<RobotIdentity>(robot);
        manager.AddComponentData(robot, new RobotPaint { Capacity = 10 });
        var enemy = Body(manager, 11, new float2(3.5f, 0.5f), AffiliationColor.Red);
        manager.AddComponent<RobotIdentity>(enemy);
        var building = Body(manager, 12, new float2(0.5f, 0.5f), AffiliationColor.Blue);
        manager.AddComponentData(building, new WorldObject { Type = WorldObjectType.Building, Building = BuildingKind.Base });
        manager.AddComponentData(building, new PaintSource { Amount = 5 });
        var zone = manager.CreateEntity(typeof(SpawnPoint), typeof(BuildingZone));
        manager.SetComponentData(zone, new SpawnPoint { ObjectId = 12, SpawnedEntity = building });
        manager.SetComponentData(zone, new BuildingZone { BlueCells = 4, RedCells = 1, NeutralCells = 3 });
        for (int x = 0; x < 3; x++)
        {
            var cell = manager.CreateEntity(typeof(ArenaCell), typeof(CellOwner));
            manager.SetComponentData(cell, new ArenaCell { Coordinate = new int2(x, 0) });
            manager.SetComponentData(cell, new CellOwner { Value = TerritoryOwner.Blue });
        }

        var context = new ObjectProgramContext(manager, robot, new ProgramExecution());
        var condition = Block("unit_compare", Field("OP", "EQ"),
            Input("A", Block("unit_entity_type", Input("ENTITY", Block("unit_candidate")))),
            Input("B", Block("unit_kind_value", Field("KIND", "Building"))));
        var match = (ObjectToken)Read(context, Block("unit_nearest_matching", Input("PREDICATE", new XElement(condition))));
        Require(match.Id == 12, "Predicate did not select the candidate building.");
        var list = (ObjectToken[])Read(context, Block("unit_matching_objects", Input("PREDICATE", condition)));
        Require(list.Length == 1 && list[0].Id == 12, "Filtered list includes the wrong objects.");
        Require(((ObjectToken)Read(context, Block("unit_nearest_enemy"))).Id == 11, "Enemy query chose the wrong object.");
        var ownBase = Block("unit_base", Field("OWNER", "Own"));
        Require((TeamColor)Read(context, Block("unit_building_owner", Input("ENTITY", new XElement(ownBase)))) == TeamColor.Blue,
            "Owner color was not returned.");
        Require((int)Read(context, Block("unit_building_percent", Input("ENTITY", ownBase), Field("SHARE", "Own"))) == 50,
            "Zone percentage incorrect.");
        Require((bool)Read(context, Block("unit_source_connected")) && (int)Read(context, Block("unit_source_paint")) == 5,
            "Source sensors incorrect.");
        Require(RobotPaintTransfer.Take(manager, robot, 2) && manager.GetComponentData<RobotPaint>(robot).Amount == 2,
            "Requested paint limit ignored.");
        Require(RobotPaintTransfer.Take(manager, robot, 20) && manager.GetComponentData<RobotPaint>(robot).Amount == 5,
            "Available paint limit ignored.");
        manager.SetComponentData(robot, LocalTransform.FromPosition(new float3(3.5f, 0.5f, 0)));
        var nearest = (PositionValue)Read(context, Block("unit_nearest_connected_point"));
        Require(nearest.X == 2.5f && nearest.Y == 0.5f, "Nearest connected cell was not returned.");
    }

    private static void CheckReplacement()
    {
        using var world = new World("Ability swap verification");
        var manager = world.EntityManager;
        var robot = Body(manager, 100, float2.zero, AffiliationColor.Blue);
        manager.AddComponentData(robot, new RobotEquipment { AutoPickupDisabled = true });
        manager.AddBuffer<CollectedUpgrade>(robot);
        var painter = Body(manager, 201, new float2(0.3f, 0), AffiliationColor.Neutral);
        var dash = Body(manager, 202, new float2(0.6f, 0), AffiliationColor.Neutral);
        manager.AddComponentData(painter, new ModulePickup { Kind = ModuleKind.Painter, Radius = 1 });
        manager.AddComponentData(dash, new ModulePickup { Kind = ModuleKind.Dash, Radius = 1 });

        Require(!ModuleEquipment.TryCollect(manager, robot, painter, 1, false), "Disabled automatic pickup was accepted.");
        Require(ModuleEquipment.TryCollect(manager, robot, painter, 1, true), "Explicit pickup failed.");
        Require(ModuleEquipment.TryCollect(manager, robot, dash, 2, true), "Second pickup failed.");
        Require(manager.GetComponentData<ModulePickup>(painter).Collected
            && manager.GetComponentData<ObjectReferenceId>(painter).Value == 0, "Previous pickup was dropped.");
        var upgrades = manager.GetBuffer<CollectedUpgrade>(robot);
        Require(upgrades.Length == 2 && upgrades[0].Kind == ModuleKind.Painter && upgrades[1].Kind == ModuleKind.Dash
            && manager.GetComponentData<RobotEquipment>(robot).AutoPickupDisabled, "Upgrades or pickup setting were lost.");
    }

    private static Entity Body(EntityManager manager, int id, float2 point, AffiliationColor color)
    {
        var entity = manager.CreateEntity(typeof(ObjectReferenceId), typeof(ColorAffiliation), typeof(LocalTransform));
        manager.SetComponentData(entity, new ObjectReferenceId { Value = id });
        manager.SetComponentData(entity, new ColorAffiliation { Color = color });
        manager.SetComponentData(entity, LocalTransform.FromPosition(new float3(point, 0)));
        return entity;
    }

    private static object Read(ObjectProgramContext context, XElement expression) =>
        context.Evaluate(((VariableCommand)Compile(Declare("read", "Object", expression))).Value);

    private static XElement Declare(string name, string type, XElement value) =>
        Block("unit_create", Field("NAME", name), Field("TYPE", type), Input("VALUE", value));
    private static XElement Block(string type, params object[] contents) => new XElement("block", new XAttribute("type", type), contents);
    private static XElement Field(string name, string value) => new XElement("field", new XAttribute("name", name), value);
    private static XElement Input(string name, XElement block) => new XElement("value", new XAttribute("name", name), block);
    private static string Document(XElement body) => new XElement("xml", Block("unit_state", Field("NAME", "Main"),
        Field("INITIAL", "TRUE"), Field("DEFAULT", "TRUE"), new XElement("next", body))).ToString();
    private static Command Compile(XElement body)
    {
        Require(BlockProgramCompiler.TryCompile(Document(body), out var program, out var error), error?.Message);
        return program.InitialState.Body.Commands.Single();
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

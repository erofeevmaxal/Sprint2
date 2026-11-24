using System;
using System.Linq;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Programming;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Sprint2.WorldObjects.Selection;
using UBlockly;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

public static class MapSelectionChecks
{
    private const BindingFlags InternalStatic = BindingFlags.Static | BindingFlags.NonPublic;
    private const string Reference = "<block type='unit_map_object' id='object'><field name='OBJECT'>8|Объект</field></block>";
    private const string Point = "<block type='unit_map_point' id='point'><field name='POINT'>1.25;-2.5|Флажок</field></block>";
    private const string Rectangle = "<block type='unit_map_area' id='area'><field name='AREA'>-1;-2;3;4|Прямоугольник</field></block>";

    public static string RunActiveSlots()
    {
        var type = typeof(MapObjectPicker).Assembly.GetType("Sprint2.Programming.MapSelectionReferences", true);
        var references = Activator.CreateInstance(type, true);
        var read = type.GetMethod("Read", BindingFlags.Instance | BindingFlags.NonPublic);
        var programs = new[] { "<xml/>", "<xml>" + Point + "</xml>" };
        int Markers(int count) => ((System.Collections.IEnumerable)read.Invoke(references, new object[] { programs, count }))
            .Cast<object>().Count();

        Require(Markers(1) == 0, "A point from an inactive slot appeared on the map.");
        Require(Markers(2) == 1, "Activating the slot should expose its point.");
        Require(Markers(1) == 0, "The point remained after the slot became inactive.");
        return "PASS: map marker cache follows the active robot count.";
    }

    public static string Run()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        Blockly.Dispose();
        Blockly.Init();

        CheckPrefabs();
        CheckBlocksAndDeletion();
        CheckLivePosition();
        CheckWallIntersection();
        return "PASS: saved selection controls, ability block compilation, cleared references, live object position and wall intersection.";
    }

    private static void CheckPrefabs()
    {
        var shell = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        var overlay = shell.GetComponentInChildren<MapSelectionOverlay>(true);
        Require(overlay != null && !overlay.raycastTarget && overlay.ShowSelections.isOn, "Missing selection controls.");
        var resources = BlockResMgr.Get();
        foreach (string type in new[] { "unit_map_object", "unit_map_point", "unit_map_area" })
        {
            var prefab = resources.LoadBlockViewPrefab(type);
            Require(prefab.GetComponentInChildren<MapObjectFieldView>(true) != null, "Missing picker for " + type);
        }
        foreach (string type in new[] { "unit_build_barrier", "unit_push_object", "unit_dash" })
            Require(resources.LoadBlockViewPrefab(type) != null, "Missing prefab for " + type);
    }

    private static void CheckBlocksAndDeletion()
    {
        var target = Value("ENTITY", Reference);
        var position = Value("POSITION", Point);
        foreach (var action in new[] {
                     ("unit_build_barrier", position, AbilityAction.BuildBarrier),
                     ("unit_push_object", target, AbilityAction.Push),
                     ("unit_dash", "", AbilityAction.Dash) })
        {
            var command = (AbilityCommand)Compile(Command(action.Item1, action.Item2));
            Require(command.Action == action.Item3, "Wrong action for " + action.Item1);
        }

        string turn = Document(Command("unit_turn_to", position));
        var commandAtPoint = (TurnToCommand)Compile(Command("unit_turn_to", position));
        var point = ((LiteralExpression<PositionValue>)commandAtPoint.Target).Value;
        Require(point.X == 1.25f && point.Y == -2.5f, "Incorrect flag coordinates.");

        string area = Command("unit_create", "<field name='NAME'>цель</field><field name='TYPE'>Area</field>"
            + Value("VALUE", Rectangle));
        Require(((VariableCommand)Compile(area)).DeclaredType == "Area", "Area does not compile as a value.");
        Require(((VariableCommand)Compile(area.Replace("-1;-2;3;4|Прямоугольник", "2|База"))).DeclaredType == "Area",
            "Base area does not compile.");

        var assembly = typeof(MapObjectPicker).Assembly;
        var referenceType = assembly.GetType("Sprint2.Programming.Model.MapReference", true);
        var selected = referenceType.GetMethod("Read", InternalStatic).Invoke(null, new object[] { "unit_map_point", "1.25;-2.5" });
        var selectionType = assembly.GetType("Sprint2.Programming.MapSelectionReferences", true);
        string cleared = (string)selectionType.GetMethod("ClearSaved", InternalStatic).Invoke(null, new[] { turn, selected });
        Require(!BlockProgramCompiler.TryCompile(cleared, out _, out var error) && error.SourceBlockId == "point",
            "Deleted point still compiles in saved tab.");

        var workspace = new Workspace();
        try
        {
            UBlockly.Xml.DomToWorkspace(UBlockly.Xml.TextToDom(turn), workspace);
            selectionType.GetMethod("ClearWorkspace", InternalStatic).Invoke(null, new[] { workspace, selected });
            Require(workspace.GetBlockById("point").GetFieldValue("POINT") == "Выбрать на карте",
                "Deleting a point did not clear the open block.");
        }
        finally { workspace.Dispose(); }

    }

    private static void CheckLivePosition()
    {
        using var world = new World("Map selection verification");
        var manager = world.EntityManager;
        var target = manager.CreateEntity(typeof(ObjectReferenceId), typeof(ColorAffiliation), typeof(LocalTransform));
        manager.SetComponentData(target, new ObjectReferenceId { Value = 8 });
        manager.SetComponentData(target, LocalTransform.FromPosition(new float3(1, 2, 0)));
        var execution = new ProgramExecution();
        var context = new ObjectProgramContext(manager, Entity.Null, execution);
        var assignment = (VariableCommand)Compile(Command("unit_create", "<field name='NAME'>цель</field>"
            + "<field name='TYPE'>Entity</field>" + Value("VALUE", Reference)));
        ObjectCommandActions.Assign(assignment, context, execution);

        var location = new PositionExpression("location", new ObjectExpression("object", ObjectQuery.Variable, variable: "цель"));
        Require(((PositionValue)context.Evaluate(location)).X == 1, "Could not read object position.");
        manager.SetComponentData(target, LocalTransform.FromPosition(new float3(5, 9, 0)));
        var moved = (PositionValue)context.Evaluate(location);
        Require(moved.X == 5 && moved.Y == 9, "Variable failed to follow the selected object.");
    }

    private static void CheckWallIntersection()
    {
        using var world = new World("Map wall verification");
        var manager = world.EntityManager;
        var wall = manager.CreateEntity(typeof(ArenaWallTriangle));
        var footprint = manager.GetBuffer<ArenaWallTriangle>(wall);
        var a = new float2(0, -2);
        var b = new float2(0.5f, -2);
        var c = new float2(0.5f, 2);
        var d = new float2(0, 2);
        footprint.Add(new ArenaWallTriangle { A = a, B = b, C = c });
        footprint.Add(new ArenaWallTriangle { A = a, B = c, C = d });

        var type = typeof(MapObjectPicker).Assembly.GetType("Sprint2.Programming.MapAreaTargets", true);
        var crossesWall = type.GetMethod("CrossesWall", InternalStatic);
        bool Overlaps(Rect bounds) => (bool)crossesWall.Invoke(null, new object[] { manager, bounds });

        Require(!Overlaps(Rect.MinMaxRect(-4, -1, -2, 1)), "A clear area was rejected.");
        Require(Overlaps(Rect.MinMaxRect(-1, -1, 1, 1)), "A rectangle crossing a wall was accepted.");
        Require(Overlaps(Rect.MinMaxRect(-1, -3, 1, 3)), "A rectangle enclosing a wall was accepted.");
        Require(Overlaps(Rect.MinMaxRect(0.1f, -1, 0.2f, 1)), "A rectangle within a wall was accepted.");
    }

    private static Command Compile(string body)
    {
        Require(BlockProgramCompiler.TryCompile(Document(body), out var program, out var error), error?.Message);
        return program.InitialState.Body.Commands.Single();
    }

    private static string Command(string type, string contents) => $"<block type='{type}'>{contents}</block>";
    private static string Value(string name, string block) => $"<value name='{name}'>{block}</value>";
    private static string Document(string body) => "<xml><block type='unit_state'><field name='NAME'>Main</field>"
        + "<field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field><next>" + body + "</next></block></xml>";

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

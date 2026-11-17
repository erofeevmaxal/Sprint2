using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Equipment;
using Sprint2.Programming;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model.Commands;
using Sprint2.Programming.Model.Expressions;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Selection;
using UBlockly;
using UBlockly.UGUI;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

public static class BlockConvenienceChecks
{
    private const string Point = "<block type='unit_map_point'><field name='POINT'>1;1|Точка</field></block>";
    private const string Object = "<block type='unit_map_object'><field name='OBJECT'>8|Объект</field></block>";
    private const string Area = "<block type='unit_map_area'><field name='AREA'>0;0;3;3|Область</field></block>";
    private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

    public static string Run()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only");
        Blockly.Dispose();
        Blockly.Init();
        CheckCatalog();
        CheckMutations();
        CheckCompilation();
        CheckExamples();
        CheckHistory();
        try { CheckViews(); }
        catch (TargetInvocationException error) { throw new Exception(error.InnerException.ToString()); }
        CheckExecution();
        return "PASS: exact palette, prefabs, optional-input roundtrip, target types, upgrade filters, own blocks, undo, automatic values, state menus, loop exit, timed exploration and saved progress. No Play Mode.";
    }

    private static void CheckCatalog()
    {
        var dialog = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/UBlockly/Source/UGUI/Prefabs/Dialogs/MutatorDialogs/Dialog_mutator_proceduredef.prefab");
        Require(new SerializedObject(dialog.GetComponent<ProcedureDefinitionMutatorDialog>()).FindProperty("m_CommandsOnly").boolValue,
            "Own block dialog exposes unsupported parameters");
        var config = ToolboxConfig.Load();
        var palette = config.BlockCategoryList.SelectMany(category => category.BlockList).ToArray();
        foreach (string removed in new[] { "unit_flee", "unit_chase", "unit_move_seconds", "unit_set", "unit_math", "unit_activate_ability", "unit_wait_until", "unit_start_shooting_target" })
            Require(!palette.Contains(removed), "Retired palette block: " + removed);
        foreach (string type in BlockFactory.Instance.GetAllBlockDefinitions().Keys)
            Require(BlockResMgr.Get().LoadBlockViewPrefab(type) != null, "Missing saved prefab: " + type);
        foreach (string path in new[] { "Assets/Game/Prefabs/ProgrammingEditor.prefab", "Assets/Game/Prefabs/ProgrammingShell.prefab" })
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var selection = root.GetComponentInChildren<ProgramBlockSelection>(true);
            Require(selection != null && selection.Editor != null && selection.SelectionFrame != null, "Selection prefab missing: " + path);
        }
    }

    private static void CheckMutations()
    {
        using var first = new WorkspaceScope();
        foreach (var pair in new[] { ("unit_navigate_to_object", "DISTANCE"), ("unit_shoot_target", "RANGE"),
                     ("unit_start_shooting", "TARGET"), ("unit_take_paint", "AMOUNT"), ("unit_nearest_object", "KIND") })
        {
            var block = first.Workspace.NewBlock(pair.Item1);
            block.SetFieldValue("ADD", pair.Item2);
            Require(block.GetInput(pair.Item2) != null, "Plus did not add " + pair);
            var node = Xml.BlockToDom(block, true);
            using var second = new WorkspaceScope();
            var restored = Xml.DomToBlock(node, second.Workspace);
            Require(restored.GetInput(pair.Item2) != null && restored.GetFieldValue("ADD") == "NONE", "Optional input lost on reload");
        }
        var wait = first.Workspace.NewBlock("unit_wait");
        wait.SetFieldValue("MODE", "CONDITION");
        Require(wait.GetInput("PREDICATE") != null && wait.GetInput("SECONDS_VALUE") == null, "Wait condition mode");
        wait.SetFieldValue("MODE", "TIME");
        Require(wait.GetInput("PREDICATE") == null && wait.GetInput("SECONDS_VALUE") != null, "Wait time mode");
    }

    private static void CheckCompilation()
    {
        foreach (string target in new[] { Object, Point })
        {
            foreach (string type in new[] { "unit_move_to_object", "unit_navigate_to_object", "unit_push_object" })
            {
                var command = Compile(Command(type, Value(type == "unit_push_object" ? "TARGET" : "ENTITY", target)));
                Require(command is TargetMovementCommand, "Target movement compilation");
            }
            Require(Compile(Command("unit_turn_to", Value("POSITION", target))) is TurnToCommand, "Turn target compilation");
            Compile(Command("unit_create", "<field name='NAME'>d</field>" + Value("VALUE", Command("unit_distance", Value("TARGET", target)))));
        }
        var ranged = (ShootingCommand)Compile(Command("unit_shoot_target", Value("TARGET", Object) + Value("RANGE", Number(3))));
        Require(ranged.Range != null, "Shooting range lost");
        Compile(Command("unit_create", "<field name='NAME'>upgrade</field>" + Value("VALUE", Command("unit_nearest_object",
            Value("KIND", Command("unit_kind_value", "<field name='KIND'>Upgrade</field>"))))));
        string shot = Command("unit_shoot", "");
        string definition = "<block type='procedures_defnoreturn'><mutation name='Mine' statements='true'/><field name='NAME'>Mine</field>"
            + "<statement name='STACK'>" + shot + "</statement></block>";
        string call = Command("procedures_callnoreturn", "<mutation name='Mine'/><field name='NAME'>Mine</field>");
        Require(Compile(call, definition) is SequenceCommand sequence && sequence.Commands.Count == 1, "Own block did not expand");
        string recursive = definition.Replace(shot, call);
        Require(!BlockProgramCompiler.TryCompile(Document(call, recursive), out _, out _), "Recursive own block accepted");
    }

    private static void CheckHistory()
    {
        var type = typeof(NativeProgrammingEditor).Assembly.GetType("Sprint2.Programming.ProgramEditHistory");
        var history = Activator.CreateInstance(type, true);
        type.GetMethod("Remember", Hidden).Invoke(history, new object[] { 0, "first" });
        Require((string)type.GetMethod("Undo", Hidden).Invoke(history, new object[] { 0, "second" }) == "first", "Undo current unsaved edit");
        Require(type.GetMethod("Undo", Hidden).Invoke(history, new object[] { 1, "other" }) == null, "Undo crossed program slots");
    }

    private static void CheckExamples()
    {
        foreach (string example in new[] { ProgramExamples.BasicBlocks, ProgramExamples.PaintFigureBlocks })
        {
            using var workspace = new WorkspaceScope();
            Xml.DomToWorkspace(Xml.TextToDom(example), workspace.Workspace);
            string restored = Xml.DomToText(Xml.WorkspaceToDom(workspace.Workspace));
            Require(BlockProgramCompiler.TryCompile(restored, out _, out var error), error?.Message ?? "Example roundtrip failed");
            var allowed = ToolboxConfig.Load().BlockCategoryList.SelectMany(category => category.BlockList).ToArray();
            Require(workspace.Workspace.GetAllBlocks().All(block => allowed.Contains(block.Type)), "Example uses removed palette block");
        }
    }

    private static void CheckViews()
    {
        var root = PrefabUtility.LoadPrefabContents("Assets/Game/Prefabs/ProgrammingShell.prefab");
        var view = root.GetComponentInChildren<WorkspaceView>(true);
        BlocklyUI.WorkspaceView = view;
        BlocklyUI.UICanvas = root.GetComponent<UnityEngine.Canvas>();
        try
        {
            view.BindModel(new Workspace());
            var assembly = typeof(NativeProgrammingEditor).Assembly;
            var defaultsType = assembly.GetType("Sprint2.Programming.ProgramBlockDefaults");
            var defaults = Activator.CreateInstance(defaultsType, true);
            var state = view.Workspace.NewBlock("unit_state");
            state.SetFieldValue("NAME", "Длинное название состояния для проверки ширины");
            view.BuildBlockView(state);
            var move = view.Workspace.NewBlock("unit_navigate_to_object");
            move.SetFieldValue("ADD", "DISTANCE");
            view.BuildBlockView(move);
            var filter = view.Workspace.NewBlock("unit_nearest_matching");
            view.BuildBlockView(filter);
            var change = view.Workspace.NewBlock("unit_change_state");
            view.BuildBlockView(change);
            defaultsType.GetMethod("Refresh", Hidden).Invoke(defaults, new object[] { view });
            Require(move.GetInput("DISTANCE").Connection.TargetBlock?.Type == "unit_int", "No automatic number");
            var shooting = view.Workspace.NewBlock("unit_start_shooting");
            shooting.SetFieldValue("ADD", "TARGET_POSITION");
            view.BuildBlockView(shooting);
            Require(shooting.GetFieldValue("TARGET_KIND") == "Position", "Target kind choice lost");
            var target = view.Workspace.NewBlock("unit_self");
            view.BuildBlockView(target);
            shooting.GetInput("TARGET").Connection.Connect(target.OutputConnection);
            defaultsType.GetMethod("Refresh", Hidden).Invoke(defaults, new object[] { view });
            Require(shooting.GetFieldValue("TARGET_KIND") == "Entity", "Target kind did not infer object");
            var legacy = view.Workspace.NewBlock("unit_ability_kind");
            var legacyView = view.BuildBlockView(legacy);
            Require(legacyView.GetComponent<CustomMeshImage>().color != Color.white, "Legacy block is white outside palette");

            var selection = root.GetComponentInChildren<ProgramBlockSelection>(true);
            var selected = (System.Collections.Generic.HashSet<string>)typeof(ProgramBlockSelection).GetField("selected", Hidden).GetValue(selection);
            selected.Add(target.ID);
            string originalClipboard = GUIUtility.systemCopyBuffer;
            try
            {
                typeof(ProgramBlockSelection).GetMethod("Copy", Hidden).Invoke(selection, null);
                var copied = System.Xml.Linq.XElement.Parse(GUIUtility.systemCopyBuffer);
                Vector2 source = view.CodingArea.InverseTransformPoint(view.GetBlockView(target).ViewTransform.position);
                Require((int)copied.Element("block").Attribute("x") == Mathf.RoundToInt(source.x), "Nested block copied with local coordinates");
                int offset = (int)copied.Attribute("pasteOffset");
                Require(offset > view.GetBlockView(target).Size.x, "Copy overlaps original");
                using var pasted = new WorkspaceScope();
                var ids = Xml.DomToWorkspace(Xml.TextToDom(copied.ToString()), pasted.Workspace);
                var position = pasted.Workspace.GetBlockById(ids[0]).XY + new Vector2(offset, 0);
                Require(position.x > source.x + view.GetBlockView(target).Size.x && Mathf.Abs(position.y - source.y) <= 0.5f,
                    "Paste does not appear beside source");
            }
            finally { GUIUtility.systemCopyBuffer = originalClipboard; selected.Clear(); }
            Require(filter.GetDescendants().Any(block => block.Type == "unit_candidate"), "No automatic filter candidate");
            Require(((FieldDropdown)change.GetField("STATE")).GetOptions().Any(option => option.Value == state.GetFieldValue("NAME")), "State menu missing definition");
            foreach (string category in new[] { "PROCEDURE", "unit", "shooting", "control" }) ((ClassicToolbox)view.Toolbox).ShowBlockCategory(category);
            var definition = view.Workspace.NewBlock("procedures_defnoreturn");
            view.BuildBlockView(definition);
            defaultsType.GetMethod("Refresh", Hidden).Invoke(defaults, new object[] { view });
            Require(view.Workspace.ProcedureDB.GetDefinitionBlocks().Contains(definition), "New own block not registered");
            var duplicate = definition.Clone();
            view.BuildBlockView(duplicate);
            defaultsType.GetMethod("Refresh", Hidden).Invoke(defaults, new object[] { view });
            Require(definition.GetFieldValue("NAME") != duplicate.GetFieldValue("NAME"), "Duplicate own block name");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
            BlocklyUI.WorkspaceView = null;
            BlocklyUI.UICanvas = null;
        }
    }

    private static void CheckExecution()
    {
        using var world = new World("Block convenience verification");
        var manager = world.EntityManager;
        var robot = manager.CreateEntity(typeof(LocalTransform), typeof(RobotMotion), typeof(PhysicsVelocity),
            typeof(ColorAffiliation), typeof(ObjectReferenceId), typeof(WorldObject));
        manager.SetComponentData(robot, LocalTransform.FromPosition(new float3(0.5f, 0.5f, 0)));
        manager.SetComponentData(robot, new ObjectReferenceId { Value = 1 });
        manager.SetComponentData(robot, new WorldObject { Type = WorldObjectType.Robot });
        var executor = manager.CreateEntity(typeof(ProgramExecutor), typeof(NavigateIntent), typeof(MoveIntent), typeof(TurnIntent), typeof(ActionProgress));
        manager.SetComponentData(executor, new ProgramExecutor { Robot = robot });
        manager.SetComponentEnabled<NavigateIntent>(executor, false);
        manager.SetComponentEnabled<MoveIntent>(executor, false);
        manager.SetComponentEnabled<TurnIntent>(executor, false);
        manager.AddComponentObject(executor, new RobotRoute());
        var execution = new ProgramExecution();
        manager.AddComponentObject(executor, execution);
        var cell = manager.CreateEntity(typeof(ArenaCell));
        manager.SetComponentData(cell, new ArenaCell { Coordinate = new int2(1, 1) });
        var system = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        string done = Command("unit_create", "<field name='NAME'>done</field>" + Value("VALUE", Number(42)));
        string body = Command("unit_break", "");
        string repeat = Command("unit_repeat", "<field name='COUNT'>4</field><statement name='BODY'>" + body + "</statement>", done);
        execution.SetProgram(Program(repeat));
        Tick(world, system, 0);
        Require(execution.Variables.ContainsKey("done"), "Break did not leave repeat");

        execution.SetProgram(Program(Command("unit_turn", "<field name='MODE'>ABSOLUTE</field><field name='DEGREES'>90</field>")));
        Tick(world, system, 0.5);
        Require(math.abs(manager.GetComponentData<TurnIntent>(executor).Degrees + 90) < 0.01f, "Absolute dial direction is inverted");
        manager.SetComponentEnabled<TurnIntent>(executor, false);
        manager.SetComponentData(executor, new ActionProgress());

        string explore = Command("unit_explore", Value("AREA", Area) + Value("INTERVAL", Number(1)) + "<statement name='BODY'>" + body + "</statement>", done);
        execution.SetProgram(Program(explore));
        // Supply a saved route to test the interpreter without building a live NavMesh or running the game.
        var progress = (IDictionary)typeof(ProgramExecution).GetField("Explorations", Hidden).GetValue(execution);
        var movementType = typeof(ProgramExecution).Assembly.GetType("Sprint2.Programming.Execution.ProgramMovement");
        var savedMovement = Activator.CreateInstance(movementType, true);
        ((System.Collections.Generic.List<float2>)movementType.GetField("Points", Hidden).GetValue(savedMovement)).Add(new float2(1.5f, 1.5f));
        progress.Add(execution.Program.InitialState.Body.Commands[0].SourceBlockId, savedMovement);
        Tick(world, system, 1);
        Require(execution.Waiting && manager.IsComponentEnabled<NavigateIntent>(executor), "Explore did not start navigating");
        Tick(world, system, 2.1);
        Require(!execution.Waiting && !manager.IsComponentEnabled<NavigateIntent>(executor), "Explore timer did not pause movement");
        Tick(world, system, 2.2);
        Require(execution.Variables.ContainsKey("done"), "Break did not leave exploration");
        Require(progress.Count == 1, "Interrupted exploration lost progress");

        var upgrade = manager.CreateEntity(typeof(ModulePickup), typeof(LocalTransform), typeof(ColorAffiliation), typeof(ObjectReferenceId), typeof(WorldObject));
        manager.SetComponentData(upgrade, new ObjectReferenceId { Value = 8 });
        manager.SetComponentData(upgrade, new WorldObject { Type = WorldObjectType.Module });
        var context = new ObjectProgramContext(manager, robot, execution);
        Require(context.ReadWorld(new WorldExpression<ObjectKind>("type", WorldValue.ObjectType,
            new ObjectExpression("target", ObjectQuery.Reference, 8))) == ObjectKind.Upgrade, "Pickup not recognized as upgrade");
    }

    private static void Tick(World world, ProgramExecutorSystem system, double time)
    {
        world.SetTime(new TimeData(time, 0.1f));
        system.Update();
    }

    private static string Number(int value) => Command("unit_int", "<field name='VALUE'>" + value + "</field>");
    private static string Value(string name, string block) => "<value name='" + name + "'>" + block + "</value>";
    private static string Command(string type, string fields, string next = "") => "<block type='" + type + "' id='" + Guid.NewGuid() + "'>" + fields + (next.Length == 0 ? "" : "<next>" + next + "</next>") + "</block>";
    private static string Document(string body, string extra = "") => "<xml><block type='unit_state'><field name='NAME'>Main</field><field name='INITIAL'>TRUE</field><field name='DEFAULT'>TRUE</field><next>" + body + "</next></block>" + extra + "</xml>";
    private static Sprint2.Programming.Model.RobotProgram Program(string body, string extra = "")
    {
        Require(BlockProgramCompiler.TryCompile(Document(body, extra), out var program, out var error), error?.Message ?? "Compile failed");
        return program;
    }
    private static Command Compile(string body, string extra = "") => Program(body, extra).InitialState.Body.Commands[0];
    private static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    private sealed class WorkspaceScope : IDisposable
    {
        internal readonly Workspace Workspace = new Workspace();
        public void Dispose() => Workspace.Dispose();
    }
}

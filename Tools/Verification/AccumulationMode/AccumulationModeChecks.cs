using System;
using System.Linq;
using System.Reflection;
using Sprint2.Match;
using Sprint2.Affiliation;
using Sprint2.Arena.Spawning;
using Sprint2.Equipment;
using Sprint2.WorldObjects.Selection;
using Sprint2.Presentation.Robots;
using Sprint2.Presentation.Simulation;
using Sprint2.Programming;
using Sprint2.Programming.Compilation;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Sprint2.WorldObjects.Paint;
using UBlockly.UGUI;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public static class AccumulationModeChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        CheckMenu();
        CheckEditing();
        var scene = SceneManager.GetSceneByPath("Assets/Game/Scenes/Simulation.unity");
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/Simulation.unity", OpenSceneMode.Additive);
        try
        {
            using var store = new BlobAssetStore(128);
            using var world = new World("Round flow verification", WorldFlags.Conversion);
            var assembly = typeof(Baker<>).Assembly;
            var settings = Activator.CreateInstance(assembly.GetType("Unity.Entities.BakingSettings", true));
            settings.GetType().GetProperty("BlobAssetStore").SetValue(settings, store);
            var fixture = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/Equipment/Prefabs/PaintStorage.prefab"));
            var generatorFixture = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/WorldObjects/StationaryPOI/Generator/Generator.prefab"));
            try
            {
                assembly.GetType("Unity.Entities.BakingUtility", true).GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { world, scene.GetRootGameObjects().Append(fixture).Append(generatorFixture).Distinct().ToArray(), settings });
            }
            finally { UnityEngine.Object.DestroyImmediate(fixture); UnityEngine.Object.DestroyImmediate(generatorFixture); }
            var manager = world.EntityManager;
            SoloSession.Accumulation = true;
            try { world.GetOrCreateSystemManaged<LocalMatchSetupSystem>().Update(); }
            finally { SoloSession.Accumulation = false; }
            using var matchQuery = manager.CreateEntityQuery(typeof(MatchState), typeof(RoundRoster));
            var match = matchQuery.GetSingletonEntity();
            var prefab = manager.GetComponentData<RoundRoster>(match).RobotPrefab;
            Check(manager.HasComponent<Prefab>(prefab) && manager.HasComponent<ProgramExecutor>(prefab), "Robot prefab not baked.");
            CheckFullPaint(manager, prefab);
            using var robots = manager.CreateEntityQuery(typeof(RobotIdentity), typeof(RobotHome));
            using var executors = manager.CreateEntityQuery(typeof(ProgramExecutor), typeof(ProgramExecution));
            Check(robots.CalculateEntityCount() == 2, "Expected one starting robot per player.");
            using (var bodies = robots.ToEntityArray(Allocator.Temp))
                foreach (var robot in bodies) CheckFullPaint(manager, robot);
            Check(manager.GetComponentData<MatchState>(match).Accumulation, "Mode not applied to ECS state.");
            using var originalExecutors = executors.ToEntityArray(Allocator.Temp);
            var save = typeof(NativeProgrammingEditor).Assembly.GetType("Sprint2.Programming.BlockProgramSave", true);
            string programXml = (string)save.GetField("Empty").GetRawConstantValue();
            Check(BlockProgramCompiler.TryCompile(programXml, out var retainedProgram, out _), "Invalid starter program.");
            foreach (var executor in originalExecutors)
                manager.GetComponentObject<ProgramExecution>(executor).SetProgram(retainedProgram);
            world.GetOrCreateSystemManaged<InitialWorldSpawnSystem>().Update();
            var captureSystem = world.GetOrCreateSystemManaged<CaptureSessionWorldSystem>();
            var restoreSystem = world.GetOrCreateSystemManaged<RestoreSessionWorldSystem>();
            captureSystem.Update();
            using var moduleQuery = manager.CreateEntityQuery(typeof(ModulePickup), typeof(ObjectReferenceId), typeof(LocalTransform));
            using var modules = moduleQuery.ToEntityArray(Allocator.Temp);
            Check(modules.Length > 0, "No modules in generated world.");
            var module = modules[0];
            var moduleStart = manager.GetComponentData<ModulePickup>(module);
            var modulePose = manager.GetComponentData<LocalTransform>(module);
            var moduleId = manager.GetComponentData<ObjectReferenceId>(module);
            var collider = manager.GetComponentData<PhysicsCollider>(module);
            using var buildingQuery = manager.CreateEntityQuery(typeof(PaintSource), typeof(ColorAffiliation));
            using var buildings = buildingQuery.ToEntityArray(Allocator.Temp);
            Check(buildings.Length > 0, "No buildings in generated world.");
            var building = buildings[0];
            var buildingColor = manager.GetComponentData<ColorAffiliation>(building);
            var source = manager.GetComponentData<PaintSource>(building);
            var clockSystem = world.GetOrCreateSystemManaged<RoundClockSystem>();
            var scoreSystem = world.GetOrCreateSystemManaged<RoundScoreSystem>();
            var nextSystem = world.GetOrCreateSystemManaged<NextRoundSystem>();
            for (int round = 1; round <= 3; round++)
            {
                captureSystem.Update();
                var collected = moduleStart;
                collected.Collected = true;
                manager.SetComponentData(module, collected);
                manager.SetComponentData(module, new ObjectReferenceId());
                manager.SetComponentData(module, new PhysicsCollider());
                manager.SetComponentData(module, LocalTransform.FromPosition(new float3(50, 50, 0)));
                manager.SetComponentData(building, new ColorAffiliation { Color = AffiliationColor.Red });
                manager.SetComponentData(building, new PaintSource { Amount = 0 });
                using (var bodies = robots.ToEntityArray(Allocator.Temp))
                foreach (var robot in bodies)
                {
                    var paint = manager.GetComponentData<RobotPaint>(robot);
                    paint.Amount = 0;
                    manager.SetComponentData(robot, paint);
                    manager.GetBuffer<CollectedUpgrade>(robot).Add(new CollectedUpgrade { Kind = ModuleKind.PaintStorage });
                    manager.SetComponentData(robot, LocalTransform.FromPosition(new float3(5, 5, 0)));
                    manager.SetComponentData(robot, new PhysicsVelocity { Linear = new float3(1, 2, 0) });
                }
                var state = manager.GetComponentData<MatchState>(match);
                state.Running = true;
                state.PlayerOneReady = state.PlayerTwoReady = true;
                state.SurrenderRequested = round == 2;
                manager.SetComponentData(match, state);
                var clock = manager.GetComponentData<RoundClock>(match);
                clock.Elapsed = round == 2 ? 1 : clock.Duration;
                manager.SetComponentData(match, clock);
                clockSystem.Update();
                Check(manager.GetComponentData<MatchState>(match).Finished, "Round did not finish.");
                scoreSystem.Update();
                if (round != 2)
                {
                    nextSystem.Update();
                    Check(manager.GetComponentData<MatchState>(match).RoundNumber == round, "Results were skipped.");
                    state = manager.GetComponentData<MatchState>(match);
                    state.NextRoundRequested = true;
                    manager.SetComponentData(match, state);
                }
                state = manager.GetComponentData<MatchState>(match);
                state.Accumulation = false;
                manager.SetComponentData(match, state);
                restoreSystem.Update();
                Check(manager.GetComponentData<ModulePickup>(module).Collected, "Ordinary mode restored the world.");
                state.Accumulation = true;
                manager.SetComponentData(match, state);
                restoreSystem.Update();
                Check(!manager.GetComponentData<ModulePickup>(module).Collected, "Pickup not restored.");
                Check(manager.GetComponentData<ObjectReferenceId>(module).Value == moduleId.Value, "Pickup reference not restored.");
                Check(manager.GetComponentData<PhysicsCollider>(module).Value == collider.Value, "Pickup collider not restored.");
                Check(math.distancesq(manager.GetComponentData<LocalTransform>(module).Position, modulePose.Position) < 0.001f,
                    "Pickup moved between rounds.");
                Check(manager.GetComponentData<ColorAffiliation>(building).Color == buildingColor.Color, "Building owner not restored.");
                Check(manager.GetComponentData<PaintSource>(building).Amount == source.Amount, "Building resources not restored.");
                nextSystem.Update();
                foreach (var executor in originalExecutors)
                {
                    var execution = manager.GetComponentObject<ProgramExecution>(executor);
                    Check(ReferenceEquals(execution.Program, retainedProgram), "Previous robot program replaced.");
                    Check(execution.CurrentState == retainedProgram.InitialState.Name && execution.Frames.Count == 1,
                        "Previous program did not restart from its initial state.");
                }
                state = manager.GetComponentData<MatchState>(match);
                Check(state.RoundNumber == round + 1 && state.RobotsPerPlayer == round + 1, "Wrong round or roster count.");
                Check(!state.Running && !state.Finished && !state.PlayerOneReady && state.PlayerTwoReady,
                    "Readiness was not reset for solo mode.");
                Check(robots.CalculateEntityCount() == (round + 1) * 2 && executors.CalculateEntityCount() == (round + 1) * 2,
                    "Expected one new robot and executor per player.");
                Check(!manager.GetComponentData<RoundResult>(match).Counted, "Score result was not reset.");
                Check(manager.GetComponentData<RoundClock>(match).Remaining == clock.Duration, "Timer not reset.");
                using (var bodies = robots.ToEntityArray(Allocator.Temp))
                foreach (var robot in bodies)
                {
                    CheckFullPaint(manager, robot);
                    Check(math.all(manager.GetComponentData<LocalTransform>(robot).Position == manager.GetComponentData<RobotHome>(robot).Pose.Position),
                        "Robot not returned home.");
                    Check(math.lengthsq(manager.GetComponentData<PhysicsVelocity>(robot).Linear) == 0, "Velocity not reset.");
                    Check(manager.GetBuffer<CollectedUpgrade>(robot).Length == 0, "Collected upgrades not reset.");
                }
                using var runners = executors.ToEntityArray(Allocator.Temp);
                Check(runners.Select(e => manager.GetComponentObject<ProgramExecution>(e)).Distinct().Count() == runners.Length,
                    "Robots share mutable execution state.");
                nextSystem.Update();
                Check(robots.CalculateEntityCount() == (round + 1) * 2, "Round advanced twice.");
            }
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        var shell = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        Check(shell.GetComponent<MatchControlsView>().SurrenderButton != null, "Surrender button missing.");
        var editor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingEditor.prefab").GetComponent<NativeProgrammingEditor>();
        Check(editor.UnitButtonPrefab != null, "Program tab prefab missing.");
        Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Arena/Assets/PlayerBases.prefab").GetComponent<RoundRobotViews>().RobotPrefab != null,
            "Roster visual prefab missing.");
        return "Passed: read-only old program UI and editable newest program; fixed world restoration across three rounds (module position/collider/reference, building owner/resources, robot upgrades); ordinary mode unaffected; mode selector; accumulation ECS initialization; one starting robot per side; three round transitions; previous programs retained and restarted; one added robot per side; home poses; independent executors; timer/readiness/results reset. No Play Mode.";
    }

    private static void CheckFullPaint(EntityManager manager, Entity robot)
    {
        var paint = manager.GetComponentData<RobotPaint>(robot);
        Check(paint.Amount == paint.Capacity && paint.Capacity == paint.BaseCapacity && paint.Capacity > 0,
            "Robot did not start the round with a full paint reserve.");
    }

    private static void CheckEditing()
    {
        const string path = "Assets/Game/Prefabs/ProgrammingShell.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        var previousWorkspace = BlocklyUI.WorkspaceView;
        var previousCanvas = BlocklyUI.UICanvas;
        string previousClipboard = GUIUtility.systemCopyBuffer;
        try
        {
            var editor = root.GetComponentInChildren<NativeProgrammingEditor>(true);
            BlocklyUI.WorkspaceView = editor.Workspace;
            BlocklyUI.UICanvas = root.GetComponent<Canvas>();
            UBlockly.Blockly.Init();
            editor.Workspace.BindModel(new UBlockly.Workspace());
            var workspace = editor.Workspace.Workspace;
            var state = workspace.NewBlock("unit_state");
            var shot = workspace.NewBlock("unit_shoot");
            state.NextConnection.Connect(shot.PreviousConnection);
            editor.Workspace.BuildBlockView(state);

            var type = typeof(NativeProgrammingEditor);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            type.GetField("accumulation", flags).SetValue(editor, true);
            type.GetField("newestSlot", flags).SetValue(editor, 1);
            type.GetField("editingAllowed", flags).SetValue(editor, true);
            type.GetField("selected", flags).SetValue(editor, 0);
            type.GetMethod("ApplyEditing", flags).Invoke(editor, null);
            Check(!editor.Workspace.BlockEditingEnabled && !editor.BlockInput.interactable
                && !editor.NewButton.interactable && !editor.LoadButton.interactable, "Previous program can be edited or replaced.");
            Check(editor.BlockInput.blocksRaycasts && editor.UnitButtons.All(button => button.interactable),
                "Read-only program cannot be selected.");

            var shotView = editor.Workspace.GetBlockView(shot);
            var pointer = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
            Vector2 position = shotView.XY;
            shotView.OnBeginDrag(pointer);
            shotView.OnDrag(pointer);
            shotView.OnEndDrag(pointer);
            Check(shot.ParentBlock == state && shotView.XY == position, "Dragging changed a locked block.");
            int blockCount = workspace.BlockDB.Count;
            typeof(BaseToolbox).GetMethod("PickBlockView", flags).Invoke(editor.Workspace.Toolbox, new object[] { pointer, shotView });
            Check(workspace.BlockDB.Count == blockCount, "Toolbox can add a block to a locked program.");

            var selection = editor.GetComponent<ProgramBlockSelection>();
            var selectionType = typeof(ProgramBlockSelection);
            var selected = (System.Collections.Generic.HashSet<string>)selectionType.GetField("selected", flags).GetValue(selection);
            selected.Add(shot.ID);
            selectionType.GetMethod("Copy", flags).Invoke(selection, null);
            var copied = System.Xml.Linq.XElement.Parse(GUIUtility.systemCopyBuffer).Element("block");
            Check((string)copied.Attribute("type") == "unit_shoot" && copied.Attribute("movable") == null
                && copied.Attribute("editable") == null && copied.Attribute("deletable") == null,
                "Copying a locked block altered its edit permissions.");

            type.GetField("selected", flags).SetValue(editor, 1);
            type.GetMethod("ApplyEditing", flags).Invoke(editor, null);
            Check(editor.Workspace.BlockEditingEnabled && editor.BlockInput.interactable && editor.LoadButton.interactable,
                "New program cannot be edited.");
            type.GetField("accumulation", flags).SetValue(editor, false);
            type.GetField("selected", flags).SetValue(editor, 0);
            type.GetMethod("ApplyEditing", flags).Invoke(editor, null);
            Check(editor.BlockInput.interactable, "Ordinary mode locks old programs.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
            BlocklyUI.WorkspaceView = previousWorkspace;
            BlocklyUI.UICanvas = previousCanvas;
            GUIUtility.systemCopyBuffer = previousClipboard;
        }
    }

    private static void CheckMenu()
    {
        var menu = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Presentation/Menu/Prefabs/StartMenu.prefab")
            .GetComponent<Sprint2.Presentation.Menu.StartMenuView>();
        Check(menu.SoloModePanel != null && menu.StandardModeButton != null && menu.AccumulationModeButton != null
            && menu.SoloBackButton != null, "Solo mode selector references missing.");
        Check(!menu.SoloModePanel.activeSelf, "Solo selector visible on initial menu.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

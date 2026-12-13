using System;
using System.Linq;
using System.Reflection;
using Sprint2.Affiliation;
using Sprint2.Match;
using Sprint2.Presentation.Results;
using Sprint2.Presentation.Simulation;
using Sprint2.Programming;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.Robots.Navigation;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Combat;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class RuleEditorChecks
{
    static void Check(bool success, string text)
    {
        if (!success) throw new Exception(text);
    }

    public static string Run()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only");
        var book = new RuleBook();
        var a = book.Place(new Vector2(4, 3));
        var b = book.Place(new Vector2(8, 9));
        var p = book.Add();
        var route = new RuleBlock(BlockKind.Patrol) { Point = a.Id, End = b.Id };
        var line = new RuleLine { Test = new RuleBlock(BlockKind.AtPoint) { Point = a.Id } };
        line.Actions.Add(route);
        p.Lines.Add(line);
        var fallback = new RuleLine { Test = new RuleBlock(BlockKind.Always) };
        fallback.Actions.Add(new RuleBlock(BlockKind.Stop));
        p.Lines.Add(fallback);
        var reloaded = JsonUtility.FromJson<RuleBook>(JsonUtility.ToJson(book));
        Check(reloaded.Programs[0].Error(reloaded) == null && reloaded.Points.Count == 2, "Save");
        var copy = p.Copy();
        copy.Lines[0].Actions[0].Point = 0;
        Check(copy.Error(book) != null && p.Error(book) == null, "Isolated copy and invalid point");
        CheckLegacyRules(book);
        CheckScene(book);
        CheckExecution(book, p, a, b);
        book.Points.Remove(a);
        Check(p.Error(book) != null, "Removed marker");
        Check(book.Place(Vector2.zero).Id != a.Id && p.Error(book) != null, "Stale marker rebound");
        return "Rule forms, reordering rows and actions, retired IDs, save, copy, scene, replacement during navigation, patrol, marker radius, ally, enemy and forward shot OK";
    }

    static void CheckLegacyRules(RuleBook book)
    {
        RuleBlock Read(int kind, int target = 0) =>
            JsonUtility.FromJson<RuleBlock>($"{{\"Kind\":{kind},\"Target\":{target}}}");
        var row = new RuleLine { Test = Read(5) };
        row.Actions.Add(Read(11, 6));
        row.Actions.Add(Read(13));
        var draft = new RuleProgram();
        draft.Lines.Add(row);
        Check(draft.Error(book) == null && row.Actions[0].Target == RuleTarget.Forward &&
            row.Actions[1].Kind == BlockKind.Wait, "Stable draft IDs");
        foreach (var old in new[] { Read(12), Read(6, 2), Read(11, 3) })
        {
            row.Actions[0] = old;
            Check(draft.Copy().Error(book) != null, "Removed action or target must be replaced");
        }
        row.Actions[0] = Read(6, 4);
        foreach (var old in new[] { Read(3), Read(2, 2), Read(2, 3) })
        {
            row.Test = old;
            Check(draft.Copy().Error(book) != null, "Removed condition must be replaced");
        }
        row.Test = Read(2, 1);
        Check(draft.Error(book) == null, "Follow nearby ally");
        row.Actions[0] = Read(11, 4);
        Check(draft.Error(book) != null, "Do not target an ally via the condition");
        row.Actions[0] = Read(11, 1);
        Check(draft.Error(book) != null, "Do not shoot at an ally");
    }

    static void CheckScene(RuleBook book)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/Main.unity");
        var shell = scene.GetRootGameObjects().Single(o => o.name == "ProgrammingShell");
        var editor = shell.GetComponent<MatchControlsView>().Editor;
        Check(editor && editor.Template && editor.Template.Caption && editor.Template.Icon && editor.Title, "Missing editor references");
        foreach (var icon in editor.GetComponentsInChildren<RuleIcon>(true))
            Check(icon.GetComponent<CanvasRenderer>(), "Missing icon renderer");
        Check(!shell.transform.Find("Header") && !shell.GetComponentInChildren<NativeProgrammingEditor>(true), "Old UI");
        Check(!shell.GetComponentInChildren<MapObjectPicker>(true) && !shell.GetComponentInChildren<MapSelectionOverlay>(true), "Old map picker");
        Check(!shell.GetComponentsInChildren<Transform>(true).Any(t => t.name == "ShowMapSelections"), "Old toggle");
        Check(shell.GetComponentInChildren<ArenaViewportNavigation>() != null, "Viewport");
        var panel = shell.GetComponent<MatchViewLayout>().SimulationPanel;
        Check(panel.anchorMin == Vector2.zero && panel.anchorMax == Vector2.one && panel.sizeDelta == Vector2.zero, "Arena bounds");
        var score = shell.GetComponentInChildren<TerritoryScoreView>();
        Check(score && ((RectTransform)score.transform).sizeDelta.x == 600 && !score.transform.Find("RedPortrait").gameObject.activeSelf, "Score");
        foreach (var t in shell.GetComponentsInChildren<Transform>(true))
            Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0, "Missing script: " + t.name);

        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(RuleEditor);
        var uiBook = JsonUtility.FromJson<RuleBook>(JsonUtility.ToJson(book));
        uiBook.Programs[0].Lines[0].Test = new RuleBlock(BlockKind.Nearby);
        var actions = uiBook.Programs[0].Lines[1].Actions;
        actions.Clear();
        actions.Add(new RuleBlock(BlockKind.Wait));
        actions.Add(new RuleBlock(BlockKind.Move));
        actions.Add(new RuleBlock(BlockKind.Shoot) { Target = RuleTarget.Forward });
        type.GetField("book", flags).SetValue(editor, uiBook);
        Canvas.ForceUpdateCanvases();
        type.GetMethod("RebuildPins", flags).Invoke(editor, null);
        type.GetMethod("Refresh", flags).Invoke(editor, null);
        Check(editor.Pins.childCount == 3 && editor.Rail.childCount == 2, "Markers and new program");
        var tab = editor.Rail.GetChild(0).GetComponent<RuleButton>();
        Check(tab.Icon.transform.GetSiblingIndex() == 0 && tab.Icon.rectTransform.rect.size == new Vector2(50, 42)
            && tab.Caption.text == "1" && tab.targetGraphic == tab.Icon, "Numbered program tab");
        Check(editor.Rows.childCount == 15 && editor.Title.text == book.Programs[0].Name, "Row layout");
        var tile = (RectTransform)editor.Rows.GetChild(2);
        Check(tile.rect.width == 46 && tile.rect.height == 46 && tile.GetComponent<RuleButton>().Icon.gameObject.activeSelf, "Square block");
        CheckForm(editor, 10, "Действие|Ждать|Секунды|1|Удалить|Готово", 3, "20");
        const string move = "Действие|Ехать к|Цель|Ближайший враг|Дистанция|0 кл.|Робот подъедет вплотную к цели.|Удалить|Готово";
        const string nearby = "Условие|Робот рядом|Кто|Враг|Радиус|5 кл.|Сработает, если между центрами\nроботов не больше 5 кл.|Удалить строку|Готово";
        CheckForm(editor, 11, move, 1, "Ехать к|Стрелять|Ждать|Отступать от|Патрулировать|Исследовать|Остановиться");
        CheckForm(editor, 11, move, 3, "Ближайший враг|Ближайший союзник|Метка А|Метка Б|+ На карте");
        CheckForm(editor, 12, "Действие|Стрелять|Цель|Вперёд|Удалить|Готово", 3,
            "Вперёд|Ближайший враг|Метка А|Метка Б|+ На карте");
        CheckForm(editor, 2, nearby, 1, "Вижу врага|Робот рядом|У метки|Всегда");
        CheckForm(editor, 2, nearby, 3, "Враг|Союзник");
        CheckForm(editor, 2, nearby, 5, "20 кл.");
        CheckReorder(editor, uiBook.Programs[0]);
        CheckAssignment(shell.GetComponent<MatchControlsView>(), book);
    }

    static void CheckReorder(RuleEditor editor, RuleProgram program)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(RuleEditor);
        object Invoke(string method, params object[] args) => type.GetMethod(method, flags).Invoke(editor, args);
        RuleButton Child(int i) => editor.Rows.GetChild(i).GetComponent<RuleButton>();
        Vector2 Center(int i) => ((RectTransform)Child(i).transform).anchoredPosition + new Vector2(23, -23);
        var scroll = editor.Rows.parent.GetComponent<ScrollRect>();
        void Start(int i)
        {
            ((Action<Vector2>)typeof(RuleButton).GetField("Press", flags).GetValue(Child(i)))(Vector2.zero);
            Check(!scroll.vertical, "Suppress scrolling while holding a command");
            Invoke("UpdateReorder", new Vector2(-100, -100), true, false);
        }
        void Cancel()
        {
            foreach (string field in new[] { "preview", "insertion" })
                UnityEngine.Object.DestroyImmediate(((RuleButton)type.GetField(field, flags).GetValue(editor)).gameObject);
            Invoke("CancelReorder");
            Check(scroll.vertical, "Restore scrolling");
        }

        var actions = program.Lines[1].Actions;
        var wait = actions[0];
        Start(10);
        Check(!(bool)Invoke("PlaceAt", Center(12), false) && actions[0] == wait, "Preview only");
        Check(!(bool)Invoke("PlaceAt", Center(2), true) && actions[0] == wait, "Do not move to a different condition");
        Cancel();
        Start(10);
        Check((bool)Invoke("PlaceAt", Center(12), true) && actions[2] == wait, "Move to end of action list");
        Cancel();
        var fallback = program.Lines[1];
        Start(6);
        Check((bool)Invoke("PlaceAt", Center(0), true) && program.Lines[0] == fallback &&
            program.Copy().Lines[0].Actions[2].Kind == BlockKind.Wait, "Move row with all its actions and save order");
        Cancel();
    }

    static void CheckAssignment(MatchControlsView view, RuleBook book)
    {
        using var world = new World("Assignment feedback");
        var em = world.EntityManager;
        var match = em.CreateEntity(typeof(MatchState), typeof(RoundRoster));
        em.SetComponentData(match, new MatchState { Running = true });
        em.AddBuffer<PlayerDeployment>(match);
        var robot = em.CreateEntity(typeof(ProgramExecutor), typeof(LocalTransform), typeof(PhysicsVelocity),
            typeof(MoveIntent), typeof(TurnIntent), typeof(NavigateIntent), typeof(ActionProgress));
        em.SetComponentData(robot, new ProgramExecutor { Robot = robot });
        em.SetComponentData(robot, LocalTransform.FromPosition(new float3((float2)book.Points[0].Position, 0)));
        var route = new RobotRoute();
        em.AddComponentObject(robot, route);
        var execution = new ProgramExecution();
        em.AddComponentObject(robot, execution);
        execution.SetProgram(RuleCompiler.Compile(book.Programs[0], book));
        var system = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        system.Update();
        Check(execution.Waiting, "Start navigating before replacement");
        route.Points.Add(Vector3.one);
        em.SetComponentData(robot, new PhysicsVelocity { Linear = new float3(1, 0, 0) });
        var replacement = book.Programs[0].Copy();
        replacement.Lines.RemoveAt(0);
        var drafts = new RuleBook();
        drafts.Programs.Add(replacement);

        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(MatchControlsView);
        void Set(string name, object value) => type.GetField(name, flags).SetValue(view, value);
        bool Applied()
        {
            type.GetMethod("CheckAssignment", flags).Invoke(view, null);
            return (float)type.GetField("appliedAt", flags).GetValue(view) >= 0;
        }

        Set("world", world);
        typeof(RuleEditor).GetField("book", flags).SetValue(view.Editor, drafts);
        var deployment = world.GetOrCreateSystemManaged<DeploymentSystem>();
        using var targets = em.CreateEntityQuery(typeof(ProgramExecutor), typeof(LocalTransform));
        Set("programTargets", targets);
        Set("draggingProgram", 0);

        var camera = Camera.main;
        var arena = new Rect(Screen.width + 100, 0, 1200, 800);
        var center = (Vector2)type.GetMethod("RobotCenter", flags).Invoke(view, new object[] { robot, arena, camera });
        Set("pointer", center + Vector2.down * (1.3f * arena.height / (2 * camera.orthographicSize) + 18));
        type.GetMethod("UpdateProgramDrag", flags).Invoke(view, new object[] { arena, new Rect(), camera, 0 });
        Check((Entity)type.GetField("programTarget", flags).GetValue(view) == robot, "Drop on the program number");

        replacement.Lines.Add(new RuleLine { Test = new RuleBlock(BlockKind.AtPoint) });
        type.GetMethod("DropProgram", flags).Invoke(view, new object[] { 0 });
        Check(type.GetField("assignedProgram", flags).GetValue(view) == null &&
            view.Editor.Hint.text.Contains("Строка 2"), "Identify the unfinished row when replacement fails");
        replacement.Lines.RemoveAt(1);
        type.GetMethod("DropProgram", flags).Invoke(view, new object[] { 0 });
        Check(!Applied(), "Previous program in the same slot must not confirm a new drop");
        deployment.Update();
        Check(Applied(), "Acknowledge the installed snapshot");
        book.Points[0].Position += Vector2.up;
        system.Update();
        book.Points[0].Position -= Vector2.up;
        Check(!execution.Waiting && !em.IsComponentEnabled<NavigateIntent>(robot) && route.Points.Count == 0 &&
            math.all(em.GetComponentData<PhysicsVelocity>(robot).Linear == float3.zero), "Do not follow the old marker");
        em.DestroyEntity(robot);
        Applied();
        Check(type.GetField("assignedProgram", flags).GetValue(view) == null, "Removed robot clears feedback");
        Set("world", null);
    }

    static void CheckForm(RuleEditor editor, int index, string fields, int fieldIndex, string expectedOption)
    {
        editor.Rows.GetChild(index).GetComponent<RuleButton>().onClick.Invoke();
        var controls = editor.Form.GetComponentsInChildren<RuleButton>();
        Check(editor.Form.gameObject.activeSelf && editor.Form.rect.width == 258 &&
            string.Join("|", controls.Select(c => c.Caption.text)) == fields, "Form: " + fields);
        var field = (RectTransform)controls[fieldIndex].transform;
        controls[fieldIndex].onClick.Invoke();
        var options = editor.Options.GetComponentsInChildren<RuleButton>();
        Check(editor.Form.gameObject.activeSelf && editor.Popup.gameObject.activeSelf &&
            editor.Popup.rect.width == 160 && Mathf.Abs(editor.Popup.position.x - field.position.x) < 1 &&
            (expectedOption.Contains("|") ? string.Join("|", options.Select(b => b.Caption.text)) == expectedOption
                : options.Any(b => b.Caption.text == expectedOption)), "Dropdown: " + expectedOption);
        controls[fieldIndex].onClick.Invoke();
        Check(editor.Form.gameObject.activeSelf && !editor.Popup.gameObject.activeSelf, "Collapse dropdown");
        controls.Last().onClick.Invoke();
        Check(!editor.Form.gameObject.activeSelf, "Done");
        foreach (var b in controls.Concat(options)) UnityEngine.Object.DestroyImmediate(b.gameObject);
    }

    static void CheckExecution(RuleBook book, RuleProgram p, Waypoint a, Waypoint b)
    {
        using var world = new World("Edit Mode rule checks");
        var em = world.EntityManager;
        var robot = em.CreateEntity(typeof(LocalTransform), typeof(PhysicsVelocity), typeof(RobotIdentity), typeof(RobotMotion),
            typeof(ProgramExecutor), typeof(NavigateIntent), typeof(ActionProgress));
        em.SetComponentData(robot, new ProgramExecutor { Robot = robot });
        em.SetComponentData(robot, LocalTransform.FromPosition(new float3(a.Position.x + 1.02f, a.Position.y, 0)));
        var execution = new ProgramExecution();
        em.AddComponentObject(robot, execution);
        execution.SetProgram(RuleCompiler.Compile(p, book));
        var system = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        system.Update();
        Check(execution.Waiting && math.all(em.GetComponentData<NavigateIntent>(robot).Point == (float2)a.Position), "First patrol point");
        a.Position = new Vector2(5, 6);
        system.Update();
        Check(math.all(em.GetComponentData<NavigateIntent>(robot).Point == (float2)a.Position), "Moving marker");
        execution.Waiting = false;
        system.Update();
        Check(execution.Waiting && math.all(em.GetComponentData<NavigateIntent>(robot).Point == (float2)b.Position), "Do not interrupt the row");
        execution.Waiting = false;
        system.Update();
        system.Update();
        Check(!execution.Waiting && execution.SourceBlockId == "line-1-0", "Re-evaluate after row");

        var enemy = em.CreateEntity(typeof(LocalTransform), typeof(RobotIdentity), typeof(ColorAffiliation));
        em.SetComponentData(enemy, LocalTransform.FromPosition(new float3(0, -3, 0)));
        em.SetComponentData(enemy, new RobotIdentity { Player = 1 });
        var ally = em.CreateEntity(typeof(LocalTransform), typeof(RobotIdentity));
        em.SetComponentData(ally, LocalTransform.FromPosition(new float3(1, 0, 0)));
        var building = em.CreateEntity(typeof(LocalTransform), typeof(WorldObject));
        em.SetComponentData(building, new WorldObject { Type = WorldObjectType.Building });
        em.SetComponentData(enemy, new ColorAffiliation { Color = AffiliationColor.Red });
        em.AddComponentData(robot, new ColorAffiliation { Color = AffiliationColor.Blue });
        em.AddComponentData(robot, new CombatHealth());
        em.AddComponentData(robot, new RobotAttack { Stamina = 10, Cost = 1 });
        em.SetComponentData(robot, LocalTransform.Identity);
        var react = new RuleLine { Test = new RuleBlock(BlockKind.Nearby) };
        react.Actions.Add(new RuleBlock(BlockKind.Move, react.Test) { Amount = 2 });
        react.Actions.Add(new RuleBlock(BlockKind.Shoot, react.Test));
        var plan = new RuleProgram();
        plan.Lines.Add(react);
        execution.SetProgram(RuleCompiler.Compile(plan, book));
        system.Update();
        var request = em.GetComponentData<NavigateIntent>(robot);
        Check(execution.Waiting && request.Target == enemy && request.StopDistance == 2, "Condition target");
        execution.Waiting = false;
        system.Update();
        Check(em.GetComponentData<RobotAttack>(robot).FireRequested, "Attack the target from the condition");

        em.DestroyEntity(enemy);
        react.Test.Target = RuleTarget.Ally;
        react.Actions.RemoveAt(1);
        execution.SetProgram(RuleCompiler.Compile(plan, book));
        system.Update();
        Check(execution.Waiting && em.GetComponentData<NavigateIntent>(robot).Target == ally, "Nearest ally, not self or building");
        execution.Waiting = false;
        em.SetComponentData(robot, new RobotAttack { Stamina = 10, Cost = 1 });
        var heading = quaternion.RotateZ(1.2f);
        em.SetComponentData(robot, LocalTransform.FromPositionRotation(float3.zero, heading));
        react.Test = new RuleBlock(BlockKind.Always);
        react.Actions.Clear();
        react.Actions.Add(new RuleBlock(BlockKind.Shoot) { Target = RuleTarget.Forward });
        execution.SetProgram(RuleCompiler.Compile(plan, book));
        system.Update();
        Check(em.GetComponentData<RobotAttack>(robot).FireRequested && !execution.Waiting &&
            math.all(em.GetComponentData<LocalTransform>(robot).Rotation.value == heading.value), "Shoot forward without target");
        Check(!new RuleBlock(BlockKind.Move) { Target = RuleTarget.Forward }.Valid(book, react.Test), "Forward only for shooting");
    }
}

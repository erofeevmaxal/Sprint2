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
using Unity.Core;
using Sprint2.WorldObjects.Selection;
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
        var route = new RuleBlock(BlockKind.Patrol) { Point = a.Id, End = b.Id, WholePath = true };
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
        Check(new RuleBlock(BlockKind.Shoot).Target == RuleTarget.Forward &&
            new RuleBlock(BlockKind.Shoot, new RuleBlock(BlockKind.Enemy)).Target == RuleTarget.Forward, "Default forward");
        CheckLegacyRules(book);
        CheckScene(book);
        CheckExecution(book, p, a, b);
        CheckCommands();
        book.Points.Remove(a);
        Check(p.Error(book) != null, "Removed marker");
        Check(book.Place(Vector2.zero).Id != a.Id && p.Error(book) != null, "Stale marker rebound");
        return "Rule forms, reordering rows and actions, retired IDs, save, copy, scene, replacement during navigation, paths, stop, turn, team signals, object loss, marker radius, ally, enemy and forward shot OK";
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
        const string move = "Действие|Ехать к|Куда|Ближайший враг|Дистанция|0 кл.|Подъедет к позиции или\nвплотную к объекту.|Удалить|Готово";
        const string nearby = "Условие|Вижу|Кого|Чужой робот|Радиус|5 кл.|В прямой видимости в пределах\nуказанного радиуса.|Удалить строку|Готово";
        CheckForm(editor, 11, move, 1, "Ехать к|Стрелять|Ждать|Отступать от|Перемещение по пути|Повернуться в сторону|Исследовать|Дать сигнал|Стоп");
        CheckForm(editor, 11, move, 3, "Ближайший враг|Ближайший союзник|Позиция А|Позиция Б|+ Позиция на карте|+ Объект на карте");
        CheckForm(editor, 12, "Действие|Стрелять|Куда|Вперёд|Удалить|Готово", 3,
            "Вперёд|Ближайший враг|Позиция А|Позиция Б|+ Позиция на карте|+ Объект на карте");
        CheckForm(editor, 2, nearby, 1, "Вижу|Сигнал|У метки|Всегда");
        CheckForm(editor, 2, nearby, 3, "Любой робот|Чужой робот|Свой робот|Позиция А|Позиция Б|+ Позиция на карте|+ Объект на карте");
        CheckForm(editor, 2, nearby, 5, "20 кл.");
        CheckReorder(editor, uiBook.Programs[0]);
        CheckSignalMenu(editor, uiBook);
        CheckAssignment(shell.GetComponent<MatchControlsView>(), book);
    }

    static void CheckSignalMenu(RuleEditor editor, RuleBook book)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var line = new RuleLine { Test = new RuleBlock(BlockKind.Signal) };
        var send = new RuleBlock(BlockKind.SendSignal);
        var move = new RuleBlock(BlockKind.Move);
        (string Name, Action Click)[] Options(RuleBlock action) =>
            ((string, Action)[])typeof(RuleEditor).GetMethod("TargetOptions", flags)
                .Invoke(editor, new object[] { line, action, (Action)(() => {}) });

        foreach (var kind in new[] { BlockKind.Move, BlockKind.Retreat, BlockKind.Turn, BlockKind.Shoot, BlockKind.SendSignal })
        {
            var action = new RuleBlock(kind);
            Options(action).Single(o => o.Name == "Цель из сигнала").Click();
            Check(action.UsesSignal && action.Valid(book, line.Test), "Signal menu without a sender: " + kind);
        }
        line.Test = new RuleBlock(BlockKind.Enemy);
        foreach (var action in new[] { send, move })
        {
            Options(action).Single(o => o.Name == "Объект условия").Click();
            Check(action.Target == RuleTarget.Condition && action.Valid(book, line.Test), "Condition object option");
            Options(action).Single(o => o.Name == "Позиция условия").Click();
            Check(action.Target == RuleTarget.ConditionPosition && action.Valid(book, line.Test), "Condition position option");
            Options(action).Single(o => o.Name == "Позиция А").Click();
            Check(action.Point == book.Points[0].Id && action.Target == RuleTarget.Point, "Replace dynamic target");
        }
        line.Test = new RuleBlock(BlockKind.AtPoint) { Point = book.Points[0].Id };
        Check(!Options(send).Any(o => o.Name == "Объект условия") &&
            Options(send).Any(o => o.Name == "Позиция условия"), "Position condition payload");
        line.Test.Point = book.Place(Vector2.zero, 999).Id;
        Check(Options(send).Any(o => o.Name == "Объект условия"), "Object marker condition payload");

        line.Actions.Add(send);
        book.Programs[0].Lines.Clear();
        book.Programs[0].Lines.Add(line);
        typeof(RuleEditor).GetMethod("Refresh", flags).Invoke(editor, null);
        editor.Rows.GetChild(4).GetComponent<RuleButton>().onClick.Invoke();
        var chips = editor.Form.GetComponentsInChildren<RuleButton>().Where(b => b.image.rectTransform.sizeDelta == new Vector2(24, 24)).ToArray();
        Check(chips.Length == 6 && chips.All(b => b.Caption.text == "") &&
            chips.Select(b => b.image.color).Distinct().Count() == 6 && chips[0].Icon.gameObject.activeSelf, "Signal swatches");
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
        var preview = (RuleButton)type.GetField("preview", flags).GetValue(editor);
        var copies = preview.GetComponentsInChildren<RuleButton>();
        Check(copies.Any(b => b.Caption.text == "если") && copies.Any(b => b.Caption.text == "Вперёд") &&
            copies.Any(b => b.Caption.text == "то") && copies.All(b => !b.image.raycastTarget), "Drag the entire row");
        var old = preview.transform.localPosition;
        Invoke("UpdateReorder", new Vector2(-125, -125), true, false);
        Check(preview.transform.localPosition != old, "Row follows the pointer");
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
        replacement.Lines.Clear();
        Check(replacement.Error(drafts) == null, "Empty draft should be valid");
        type.GetMethod("DropProgram", flags).Invoke(view, new object[] { 0 });
        Check(!Applied(), "Previous program in the same slot must not confirm a new drop");
        deployment.Update();
        Check(Applied(), "Acknowledge the installed snapshot");
        book.Points[0].Position += Vector2.up;
        system.Update();
        book.Points[0].Position -= Vector2.up;
        Check(!execution.Waiting && execution.Warning == null && execution.SourceBlockId == null &&
            !em.IsComponentEnabled<NavigateIntent>(robot) && route.Points.Count == 0 &&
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
        var delete = controls.Single(c => c.Caption.text.StartsWith("Удалить"));
        Check(delete.image.color.r > 2 * delete.image.color.g, "Red delete button");
        var field = (RectTransform)controls[fieldIndex].transform;
        controls[fieldIndex].onClick.Invoke();
        var options = editor.Options.GetComponentsInChildren<RuleButton>();
        Check(editor.Form.gameObject.activeSelf && editor.Popup.gameObject.activeSelf &&
            editor.Popup.rect.width == 195 && Mathf.Abs(editor.Popup.position.x - field.position.x) < 1 &&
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
            typeof(ProgramExecutor), typeof(NavigateIntent), typeof(ActionProgress), typeof(TurnIntent), typeof(MoveIntent));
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
        execution.LastActionSucceeded = true;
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
        react.Actions.Add(new RuleBlock(BlockKind.Shoot) { Target = RuleTarget.Condition });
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

    static void CheckCommands()
    {
        using var world = new World("Path and signal checks");
        var em = world.EntityManager;
        var runner = world.GetOrCreateSystemManaged<ProgramExecutorSystem>();
        var book = new RuleBook();
        var trigger = book.Place(new Vector2(8, 0));
        var mark = book.Place(new Vector2(4, 0), 77);
        var path = book.AddPath(new()
        {
            new RouteVertex { Position = Vector2.right },
            new RouteVertex { Position = Vector2.right * 2 },
            new RouteVertex { Position = Vector2.right * 3 }
        });
        Check(mark.Name == "X" && path.Name == "П1" && trigger.Name == "А", "Independent marker names");
        var target = em.CreateEntity(typeof(LocalTransform), typeof(ObjectReferenceId));
        em.SetComponentData(target, LocalTransform.FromPosition(new float3(4, 0, 0)));
        em.SetComponentData(target, new ObjectReferenceId { Value = 77 });

        Entity AddRobot(int player)
        {
            var e = em.CreateEntity(typeof(LocalTransform), typeof(RobotIdentity), typeof(PhysicsVelocity),
                typeof(ProgramExecutor), typeof(NavigateIntent), typeof(ActionProgress), typeof(MoveIntent), typeof(TurnIntent));
            em.SetComponentData(e, LocalTransform.Identity);
            em.SetComponentData(e, new RobotIdentity { Player = player });
            em.SetComponentData(e, new ProgramExecutor { Robot = e, Player = player });
            em.AddComponentObject(e, new ProgramExecution());
            return e;
        }

        void Set(Entity e, params RuleLine[] lines)
        {
            var program = new RuleProgram();
            program.Lines.AddRange(lines);
            em.GetComponentObject<ProgramExecution>(e).SetProgram(RuleCompiler.Compile(program, book));
            em.SetComponentEnabled<NavigateIntent>(e, false);
            em.SetComponentEnabled<TurnIntent>(e, false);
            em.SetComponentEnabled<MoveIntent>(e, false);
        }
        RuleLine Always(params RuleBlock[] actions)
        {
            var line = new RuleLine { Test = new RuleBlock(BlockKind.Always) };
            line.Actions.AddRange(actions);
            return line;
        }

        var robot = AddRobot(0);
        var state = em.GetComponentObject<ProgramExecution>(robot);
        var move = new RuleBlock(BlockKind.Patrol) { Point = path.Id };
        var overrideLine = new RuleLine
        {
            Test = new RuleBlock(BlockKind.AtPoint) { Point = trigger.Id },
            Actions = { new RuleBlock(BlockKind.Turn) { Point = mark.Id, Target = RuleTarget.Point } }
        };
        var saved = JsonUtility.FromJson<RuleBook>(JsonUtility.ToJson(book));
        Check(saved.Find(path.Id).Vertices.Count == 3 && saved.Find(mark.Id).ObjectId == 77, "Saved marker data");
        void Arrive()
        {
            state.LastActionSucceeded = true;
            state.Waiting = false;
            runner.Update();
        }
        bool Going(int x) => state.Waiting && em.IsComponentEnabled<NavigateIntent>(robot) &&
            em.GetComponentData<NavigateIntent>(robot).Point.x == x;
        Set(robot, overrideLine, Always(move));
        runner.Update();
        Check(Going(1), "Begin path");
        Arrive();
        Check(Going(2), "Advance path");
        trigger.Position = Vector2.zero;
        runner.Update();
        Check(!em.IsComponentEnabled<NavigateIntent>(robot) && em.IsComponentEnabled<TurnIntent>(robot) &&
            math.abs(em.GetComponentData<TurnIntent>(robot).Degrees + 90) < 0.01f, "Interrupt path and turn");
        trigger.Position = Vector2.right * 8;
        state.Waiting = false;
        em.SetComponentEnabled<TurnIntent>(robot, false);
        runner.Update();
        runner.Update();
        Check(Going(2), "Resume at unfinished vertex");
        Arrive();
        Check(Going(3), "Third vertex");
        Arrive();
        runner.Update();
        Check(Going(1), "Loop to first vertex");

        move.WholePath = true;
        Set(robot, overrideLine, Always(move, new RuleBlock(BlockKind.Stop)));
        runner.Update();
        trigger.Position = Vector2.zero;
        Arrive();
        Check(Going(2), "Uninterruptible route");
        Arrive();
        Check(Going(3), "Complete route before testing again");
        Arrive();
        Check(em.IsComponentEnabled<TurnIntent>(robot), "Recheck condition at end of whole path");
        Set(robot, Always(new RuleBlock(BlockKind.Stop), new RuleBlock(BlockKind.Turn)));
        runner.Update();
        runner.Update();
        Check(state.Stopped && !state.Waiting && !em.IsComponentEnabled<TurnIntent>(robot), "Persistent stop");

        var sender = AddRobot(0);
        var other = AddRobot(1);
        var send = new RuleBlock(BlockKind.SendSignal)
            { Mode = SignalMode.Timed, Amount = 2, Signal = SignalColor.Blue, Point = trigger.Id };
        var receive = new RuleLine
        {
            Test = new RuleBlock(BlockKind.Signal) { Signal = SignalColor.Blue },
            Actions = { new RuleBlock(BlockKind.Move) { Target = RuleTarget.Signal } }
        };
        world.SetTime(new TimeData(1, 0.016f));
        Set(sender, Always(send, new RuleBlock(BlockKind.Stop)));
        runner.Update();
        Set(robot, receive);
        Set(other, receive);
        runner.Update();
        Check(!state.Stopped && Going(0) && !em.IsComponentEnabled<NavigateIntent>(other), "Team position payload");
        world.SetTime(new TimeData(3, 0.016f));
        Set(robot, receive);
        runner.Update();
        Check(!state.Waiting, "Expired signal");
        send.Mode = SignalMode.On;
        send.Point = mark.Id;
        Set(sender, Always(send, new RuleBlock(BlockKind.Stop)));
        runner.Update();
        runner.Update();
        Check(state.Waiting && em.GetComponentData<NavigateIntent>(robot).Target == target, "Signal tracks object");
        em.SetComponentData(target, new ObjectReferenceId());
        runner.Update();
        Check(state.Stopped && state.LostAt == 3, "Collected signal object leaves field without destroying entity");
        em.SetComponentData(target, new ObjectReferenceId { Value = 77 });
        send.Point = 0;
        Set(sender, Always(send, new RuleBlock(BlockKind.Stop)));
        runner.Update();
        Set(robot, receive);
        runner.Update();
        Check(!state.Waiting, "No target in empty signal");

        var sight = new RuleLine
        {
            Test = new RuleBlock(BlockKind.Enemy),
            Actions = { send, new RuleBlock(BlockKind.Stop) }
        };
        em.AddComponentData(other, new ObjectReferenceId { Value = 10123 });
        em.SetComponentData(other, LocalTransform.FromPosition(new float3(6, 0, 0)));
        send.Target = RuleTarget.ConditionPosition;
        Set(sender, sight);
        runner.Update();
        em.SetComponentData(other, LocalTransform.FromPosition(new float3(7, 0, 0)));
        Set(robot, receive);
        runner.Update();
        Check(Going(6) && em.GetComponentData<NavigateIntent>(robot).FixedPoint, "Share detected position");
        send.Target = RuleTarget.Condition;
        Set(sender, sight);
        runner.Update();
        Set(robot, receive);
        runner.Update();
        Check(state.Waiting && em.GetComponentData<NavigateIntent>(robot).Target == other, "Share detected robot");
        send.Mode = SignalMode.Off;
        Set(sender, Always(send, new RuleBlock(BlockKind.Stop)));
        runner.Update();
        Set(robot, receive);
        runner.Update();
        Check(!state.Waiting, "Switch off");
        Set(robot, new RuleLine
        {
            Test = new RuleBlock(BlockKind.Enemy) { Target = RuleTarget.Point, Point = mark.Id, Amount = 5 },
            Actions = { new RuleBlock(BlockKind.Move) { Target = RuleTarget.Condition } }
        });
        runner.Update();
        Check(state.Waiting && em.GetComponentData<NavigateIntent>(robot).Target == target, "See marked object");
        em.DestroyEntity(target);
        runner.Update();
        Check(state.Stopped && state.LostAt == 3 && !state.Waiting && !em.IsComponentEnabled<NavigateIntent>(robot),
            "Stop immediately on object loss");
    }
}

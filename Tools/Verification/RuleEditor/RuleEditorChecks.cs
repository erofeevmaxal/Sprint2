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
        CheckMoveDefaults();
        CheckLegacyRules(book);
        CheckScene(book);
        CheckExecution(book, p, a, b);
        CheckCommands();
        book.Points.Remove(a);
        Check(p.Error(book) != null, "Removed marker");
        Check(book.Place(Vector2.zero).Id != a.Id && p.Error(book) != null, "Stale marker rebound");
        return "Yellow paths, row trash, hints, hover animation, Stop, on/off/switched signal and pulse, move defaults and timer, inline second condition, rule forms, reordering rows and actions, retired IDs, save, copy, scene, replacement during navigation, paths, stop, turn, team signals, queued pulses, paired conditions, damage, death, object loss, marker lifetime, pin scaling, ally, enemy and forward shot OK";
    }

    static void CheckMoveDefaults()
    {
        var book = new RuleBook();
        var sight = new RuleBlock(BlockKind.Enemy);
        RuleBlock Drive() => new RuleBlock(BlockKind.Move, sight, book);
        var empty = Drive();
        Check(empty.Target == RuleTarget.Point && empty.Point == 0 && !empty.Valid(book, sight), "Require a marker");
        var path = book.AddPath(new() { new RouteVertex(), new RouteVertex { Position = Vector2.up } });
        Check(!Drive().Valid(book, sight) && new RuleBlock(BlockKind.Patrol, book: book).Point == path.Id, "Paths are separate");
        var obj = book.Place(Vector2.zero, 999);
        Check(Drive().Point == obj.Id, "Object marker fallback");
        var first = book.Place(Vector2.up);
        book.Place(Vector2.right);
        var drive = Drive();
        Check(drive.Point == first.Id && drive.Target == RuleTarget.Point && drive.Valid(book, sight) &&
            new RuleBlock(BlockKind.AtPoint, book: book).Point == first.Id, "Prefer first positional marker");
        drive.Amount = 6;
        drive.SetTarget(RuleTarget.Forward);
        Check(drive.Amount == 1 && drive.Point == 0 && !drive.NeedsPoint, "Clear distance on switching to time");
        drive.Amount = 12;
        drive.SetTarget(RuleTarget.Point, first.Id);
        Check(drive.Amount == 0 && drive.Valid(book, sight), "Clear time on switching back to distance");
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
        Check(draft.Error(book) == null, "Allow the object of any robot sight condition");
        row.Actions[0] = Read(11, 1);
        Check(draft.Error(book) == null, "Healer can aim at an ally");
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
        var portrait = score.transform.Find("RedPortrait");
        Check(score.Timer && ((RectTransform)score.transform).sizeDelta.x == 600 && (!portrait || !portrait.gameObject.activeSelf), "Score");
        foreach (var t in shell.GetComponentsInChildren<Transform>(true))
            Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0, "Missing script: " + t.name);

        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(RuleEditor);
        var uiBook = JsonUtility.FromJson<RuleBook>(JsonUtility.ToJson(book));
        uiBook.Programs[0].Lines[0].Test = new RuleBlock(BlockKind.Nearby);
        var actions = uiBook.Programs[0].Lines[1].Actions;
        actions.Clear();
        actions.Add(new RuleBlock(BlockKind.Wait));
        actions.Add(new RuleBlock(BlockKind.Move, book: uiBook));
        actions.Add(new RuleBlock(BlockKind.Shoot) { Target = RuleTarget.Forward });
        type.GetField("book", flags).SetValue(editor, uiBook);
        Canvas.ForceUpdateCanvases();
        type.GetMethod("RebuildPins", flags).Invoke(editor, null);
        type.GetMethod("Refresh", flags).Invoke(editor, null);
        Check(editor.Pins.childCount == 5 && editor.Rail.childCount == 2, "Markers, leaders and new program");
        var tab = editor.Rail.GetChild(0).GetComponent<RuleButton>();
        Check(tab.Icon.transform.GetSiblingIndex() == 0 && tab.Icon.rectTransform.rect.size == new Vector2(50, 42)
            && tab.Caption.text == "1" && tab.targetGraphic == tab.Icon, "Numbered program tab");
        Check(editor.Rows.anchoredPosition.x == 0, "No reserved gutter");
        Check(editor.Rows.childCount == 17 && editor.Title.text == book.Programs[0].Name, "Row layout");
        var tile = (RectTransform)editor.Rows.GetChild(2);
        Check(tile.rect.width == 46 && tile.rect.height == 46 && tile.GetComponent<RuleButton>().Icon.gameObject.activeSelf, "Square block");
        CheckForm(editor, 12, "Действие|Ждать|Секунды|1|Удалить|Готово", 3, "20");
        const string move = "Действие|Ехать|Направление|Позиция А|Способ|Искать путь|Режим|Пока условие|Дистанция|0 кл.|Подъедет к позиции или\nвплотную к объекту.|Удалить|Готово";
        const string nearby = "Условие|Вижу|Кого|Чужой робот|Дистанция|Не более чем|Радиус|5 кл.|В прямой видимости не дальше\nуказанного расстояния.|Удалить строку|Готово";
        CheckForm(editor, 13, move, 1, "Ехать|Стрелять|Ждать|Отступать от|Повернуться в сторону|Исследовать|Дать сигнал|Стоп");
        CheckForm(editor, 13, move, 3, "Вперёд|Свободное место рядом|По пути|Ближайший враг|Ближайший союзник|Позиция А|Позиция Б|+ Позиция на карте|+ Объект на карте");
        CheckForm(editor, 14, "Действие|Стрелять|Куда|Вперёд|Режим|Дождаться перезарядки|Удалить|Готово", 3,
            "Вперёд|Ближайший враг|Ближайший союзник|Позиция А|Позиция Б|+ Позиция на карте|+ Объект на карте");
        CheckForm(editor, 2, nearby, 1, "Вижу|Сигнал|Получил урон|Робот умер|У метки|Запас краски|Всегда");
        CheckForm(editor, 2, nearby, 3, "Любой робот|Чужой робот|Свой робот|Позиция А|Позиция Б|+ Позиция на карте|+ Объект на карте");
        CheckForm(editor, 2, nearby, 5, "Не более чем|Не меньше чем");
        CheckForm(editor, 2, nearby, 7, "20 кл.");
        actions[1].SetTarget(RuleTarget.Forward);
        type.GetMethod("Refresh", flags).Invoke(editor, null);
        actions[1].WholePath = true;
        CheckForm(editor, 13, "Действие|Ехать|Направление|Вперёд|Режим|Весь путь сразу|Секунды|1|Поедет прямо в направлении,\nкуда повёрнут робот.|Удалить|Готово", 7, "20");
        actions[1].SetTarget(RuleTarget.Point);
        type.GetMethod("Refresh", flags).Invoke(editor, null);
        var missing = editor.Rows.GetChild(13).GetComponent<RuleButton>();
        missing.onClick.Invoke();
        var field = editor.Form.GetComponentsInChildren<RuleButton>().Single(b => b.Caption.text == "Выберите метку");
        Check(missing.image.color.r > missing.image.color.g * 2 && field.image.color == missing.image.color,
            "Missing target has red tile and red marker field");
        actions[1].SetTarget(RuleTarget.Point, uiBook.Points[0].Id);
        type.GetMethod("Refresh", flags).Invoke(editor, null);
        CheckEditorDetails(editor, uiBook, (RectTransform)score.transform);
        CheckReorder(editor, uiBook.Programs[0]);
        CheckSignalMenu(editor, uiBook);
        CheckControls(shell, editor, uiBook);
        CheckAssignment(shell.GetComponent<MatchControlsView>(), book);
    }

    static void CheckEditorDetails(RuleEditor editor, RuleBook book, RectTransform score)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(RuleEditor);
        object Call(string name, params object[] args) => type.GetMethod(name, flags).Invoke(editor, args);
        RuleButton Cell(int index) => editor.Rows.GetChild(index).GetComponent<RuleButton>();
        var hover = typeof(RuleButton).GetField("Hover", flags);
        Check(editor.Rows.GetComponentsInChildren<RuleButton>(true).All(button => hover.GetValue(button) == null),
            "No tips on numbers, conditions, actions or add buttons");
        Cell(0).onClick.Invoke();
        Check(!editor.Popup.gameObject.activeSelf, "No row menu");
        var number = Cell(0).image.rectTransform;
        var trash = number.GetComponentsInChildren<RuleButton>(true).Single(button => button != Cell(0));
        void PointAt(float x, float delta)
        {
            var screen = RectTransformUtility.WorldToScreenPoint(null, number.TransformPoint(x, -23, 0));
            Call("UpdateRowDeletes", screen, delta);
        }
        Canvas.ForceUpdateCanvases();
        PointAt(-10, 0.2f);
        Check(!trash.gameObject.activeSelf, "Hidden until number hover");
        PointAt(10, 0.06f);
        Check(trash.gameObject.activeSelf && trash.transform.localScale.x > 0 && trash.transform.localScale.x < 1,
            "Animated delete button");
        PointAt(30, 0.2f);
        var rectTrash = trash.image.rectTransform;
        Check(trash.gameObject.activeSelf && trash.image.color.r > trash.image.color.g * 2 &&
            rectTrash.rect.width == rectTrash.rect.height && trash.Icon.gameObject.activeSelf &&
            rectTrash.TransformPoint(rectTrash.rect.min).x >= number.TransformPoint(number.rect.max).x - 0.01f,
            "Red square on the right remains visible over trash");
        PointAt(54, 0.2f);
        Check(!trash.gameObject.activeSelf, "Hide trash immediately on leave");
        PointAt(10, 0.2f);
        var lines = book.Programs[0].Lines;
        var first = lines[0];
        var second = lines[1];
        var training = type.GetField("training", flags);
        training.SetValue(editor, true);
        trash.onClick.Invoke();
        training.SetValue(editor, false);
        Check(lines.Count == 1 && lines[0] == second, "Delete exactly the hovered line");
        lines.Insert(0, first);
        Call("Refresh");
        var root = (RectTransform)editor.transform;
        var hint = (RectTransform)editor.Hint.transform.parent;
        foreach (var b in new[] { editor.Copy, editor.Paste, editor.Clear })
        {
            Call("Tooltip", b, (Func<string>)(() => "Проверка"));
            ((Action)hover.GetValue(b))();
            Vector2 cursor = new Vector2(root.rect.width / 2, 80);
            Call("PositionCursorHint", RectTransformUtility.WorldToScreenPoint(null,
                root.TransformPoint(root.rect.xMin + cursor.x, root.rect.yMax - cursor.y, 0)));
            Check(hint.gameObject.activeSelf && hint.GetComponent<Image>().color == (Color)new Color32(255, 215, 120, 255)
                && -hint.anchoredPosition.y > cursor.y, "Gold hint below the pointer");
            Call("HideHint");
        }

        var actions = book.Programs[0].Lines[1].Actions;
        actions.Add(new RuleBlock(BlockKind.Stop));
        Call("Refresh");
        Check(Cell(15).Caption.text == "Стоп" && editor.Rows.childCount == 17, "No action plus after Stop");
        actions.RemoveAt(actions.Count - 1);
        Call("Refresh");

        var options = ((string Name, Action Click)[])Call("PathOptions", new RuleBlock(BlockKind.Patrol), (Action)(() => {}));
        options.Single(o => o.Name == "+ Нарисовать путь").Click();
        Canvas.ForceUpdateCanvases();
        var tools = editor.Pins.GetComponentsInChildren<RuleButton>().Where(b =>
            b.Caption.text == "Шаг назад" || b.Caption.text == "Готово").ToArray();
        Check(tools.Length == 2, "Plain path button captions");
        float bottom = root.InverseTransformPoint(score.TransformPoint(score.rect.min)).y;
        foreach (var b in tools)
        {
            var rect = (RectTransform)b.transform;
            Check(root.InverseTransformPoint(rect.TransformPoint(rect.rect.max)).y < bottom, "Path controls below score");
            Check(root.InverseTransformPoint(rect.TransformPoint(rect.rect.min)).y >
                root.InverseTransformPoint(hint.TransformPoint(hint.rect.max)).y, "Path hint below buttons");
        }
        Call("CancelPick");
        var path = book.AddPath(new() { new RouteVertex(), new RouteVertex { Position = Vector2.up } });
        var chosen = type.GetField("chosen", flags);
        chosen.SetValue(editor, path);
        Call("RebuildPins");
        Call("DrawPaths", Camera.main);
        var node = editor.Pins.GetComponentsInChildren<RuleButton>().Single(b => b.Caption.text == path.Name);
        Check(node.image.color == (Color)new Color32(255, 215, 120, 255) && node.Caption.color.r < 0.2f,
            "Selected path uses gold with dark text");
        chosen.SetValue(editor, null);
        book.Points.Remove(path);
        Call("RebuildPins");
        Call("Refresh");
    }

    static void CheckSignalMenu(RuleEditor editor, RuleBook book)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var line = new RuleLine { Test = new RuleBlock(BlockKind.Signal) };
        var send = new RuleBlock(BlockKind.SendSignal);
        var move = new RuleBlock(BlockKind.Move);
        (string Name, Action Click)[] Options(RuleBlock action) =>
            ((string, Action)[])typeof(RuleEditor).GetMethod("TargetOptions", flags)
                .Invoke(editor, new object[] { line, action, (Action)(() => {}), false });

        foreach (var kind in new[] { BlockKind.Move, BlockKind.Retreat, BlockKind.Turn, BlockKind.Shoot, BlockKind.SendSignal })
        {
            var action = new RuleBlock(kind);
            Options(action).Single(o => o.Name == "Цель из сигнала").Click();
            Check(action.UsesSignal && action.Valid(book, line.Test), "Signal menu without a sender: " + kind);
        }
        line.Test.Mode = SignalMode.Off;
        Check(!Options(send).Any(o => o.Name == "Цель из сигнала") &&
            !new RuleBlock(BlockKind.Turn) { Target = RuleTarget.Signal }.Valid(book, line.Test), "No data from off signal");
        line.Test.Mode = SignalMode.On;
        Options(send).Single(o => o.Name == "Моя позиция").Click();
        Check(send.Target == RuleTarget.SelfPosition && send.SendsData && send.Valid(book, line.Test) &&
            !Options(move).Any(o => o.Name == "Моя позиция"), "Send my position");
        line.Test = new RuleBlock(BlockKind.Enemy);
        foreach (var action in new[] { send, move, new RuleBlock(BlockKind.Shoot) })
        {
            Options(action).Single(o => o.Name == "Увиденный").Click();
            Check(action.Target == RuleTarget.Condition && action.Valid(book, line.Test), "Condition object option");
            Check(!Options(action).Any(o => o.Name == "Позиция условия"), "Sight returns a robot only");
            Options(action).Single(o => o.Name == "Позиция А").Click();
            Check(action.Point == book.Points[0].Id && action.Target == RuleTarget.Point, "Replace dynamic target");
        }
        line.Test = new RuleBlock(BlockKind.Damaged);
        Check(Options(move).Any(o => o.Name == "Получивший урон") &&
            !Options(send).Any(o => o.Name == "Позиция условия"), "Damage subject");
        line.Second = new RuleBlock(BlockKind.Signal);
        Check(Options(move).Any(o => o.Name == "Цель из сигнала") &&
            Options(move).Any(o => o.Name == "Получивший урон"), "Independent targets in an AND row");
        line.Test = new RuleBlock(BlockKind.Died);
        Check(!Options(send).Any(o => o.Name == "Получивший урон" || o.Name == "Объект условия" ||
            o.Name == "Позиция условия"), "Death offers no subject");
        line.Actions.Add(move);
        Options(line.Test).Single(o => o.Name == "Я").Click();
        Check(line.Predicate.OwnDeath && line.Actions.Count == 0, "Remove non-signal actions on own death");
        Options(send).Single(o => o.Name == "Где я умер").Click();
        Check(send.Target == RuleTarget.SelfPosition && send.SendsData, "Death position payload");
        var choices = ((string, Action)[])typeof(RuleEditor).GetMethod("Kinds", flags)
            .Invoke(editor, new object[] { line, null, false });
        Check(choices.Length == 1 && choices[0].Item1 == "Дать сигнал", "Death actions");
        Options(move).Single(o => o.Name == "Свободное место рядом").Click();
        Check(move.FreeNearby && move.Amount > 0, "Nearby move selection");
        line.Second = new RuleBlock(BlockKind.Enemy);
        Check(!line.Valid(book), "Two non-signals rejected");
        line.Second = line.Test = new RuleBlock(BlockKind.Signal);
        Check(!line.Valid(book), "Two signals rejected");
        line.Second = new RuleBlock();
        line.Test = new RuleBlock(BlockKind.AtPoint) { Point = book.Points[0].Id };
        Check(!Options(send).Any(o => o.Name == "Объект условия") &&
            Options(send).Any(o => o.Name == "Позиция условия"), "Position condition payload");
        line.Test.Point = book.Place(Vector2.zero, 999).Id;
        Check(Options(send).Any(o => o.Name == "Объект условия"), "Object marker condition payload");

        Options(send).Single(o => o.Name == "Без данных").Click();
        line.Test = new RuleBlock(BlockKind.Signal);
        line.Actions.Add(send);
        book.Programs[0].Lines.Clear();
        book.Programs[0].Lines.Add(line);
        typeof(RuleEditor).GetMethod("Refresh", flags).Invoke(editor, null);
        editor.Rows.GetChild(5).GetComponent<RuleButton>().onClick.Invoke();
        Check(editor.Form.GetComponentsInChildren<RuleButton>().Any(b => b.Caption.text == "Без данных"), "No data caption");
        var chips = editor.Form.GetComponentsInChildren<RuleButton>().Where(b => b.image.rectTransform.sizeDelta == new Vector2(24, 24)).ToArray();
        Check(chips.Length == 6 && chips.All(b => b.Caption.text == "") &&
            chips.Select(b => b.image.color).Distinct().Count() == 6 && chips[0].Icon.gameObject.activeSelf, "Signal swatches");
        editor.Rows.GetChild(2).GetComponent<RuleButton>().onClick.Invoke();
        editor.Form.GetComponentsInChildren<RuleButton>().Single(b => b.Caption.text == "Горит").onClick.Invoke();
        var states = editor.Options.GetComponentsInChildren<RuleButton>();
        Check(string.Join("|", states.Select(b => b.Caption.text)) == "Горит|Выключен|Переключился", "Signal state options");
        var training = typeof(RuleEditor).GetField("training", flags);
        training.SetValue(editor, true);
        states[1].onClick.Invoke();
        training.SetValue(editor, false);
        Check(line.Test.SignalOff && book.Programs[0].Copy().Lines[0].Test.SignalOff, "Off condition persists");
        editor.Form.GetComponentsInChildren<RuleButton>().Single(b => b.Caption.text == "Выключен").onClick.Invoke();
        training.SetValue(editor, true);
        editor.Options.GetComponentsInChildren<RuleButton>().Single(b => b.Caption.text == "Переключился").onClick.Invoke();
        training.SetValue(editor, false);
        Check(line.Test.SignalSwitched && book.Programs[0].Copy().Lines[0].Test.SignalSwitched,
            "Switched condition persists");
    }

    static void CheckControls(GameObject shell, RuleEditor editor, RuleBook book)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(RuleEditor);
        var sounds = shell.GetComponent<Sprint2.Presentation.Audio.MatchSounds>();
        Check(sounds.MarkerRemoved && sounds.MarkerRemoved.length > 0.1f, "Marker deletion clip on shell");

        var line = book.Programs[0].Lines[0];
        line.Test = new RuleBlock(BlockKind.Enemy);
        var shot = new RuleBlock(BlockKind.Shoot);
        line.Actions.Clear();
        line.Actions.Add(shot);
        foreach (var target in new[] { RuleTarget.Enemy, RuleTarget.Ally, RuleTarget.Any, RuleTarget.Point })
        {
            line.Test.Target = target;
            line.Test.Point = target == RuleTarget.Point ? book.Points.Last().Id : 0;
            shot.Target = RuleTarget.Forward;
            type.GetMethod("Refresh", flags).Invoke(editor, null);
            editor.Rows.GetChild(5).GetComponent<RuleButton>().onClick.Invoke();
            editor.Form.GetComponentsInChildren<RuleButton>().Single(b => b.Caption.text == "Вперёд").onClick.Invoke();
            var option = editor.Options.GetComponentsInChildren<RuleButton>().Single(b => b.Caption.text == "Увиденный");
            Check(option.interactable && option.transform.GetSiblingIndex() == 0, "Visible sight target " + target);

            // Disable draft persistence before invoking the real option handler.
            var training = type.GetField("training", flags);
            training.SetValue(editor, true);
            option.onClick.Invoke();
            training.SetValue(editor, false);
            Check(shot.Target == RuleTarget.Condition && line.Valid(book) &&
                editor.Form.GetComponentsInChildren<RuleButton>().Any(b => b.Caption.text == "Увиденный"),
                "Shoot at the sight object " + target);
        }

        var latch = type.GetField("training", flags);
        void Click(RuleButton button)
        {
            latch.SetValue(editor, true);
            button.onClick.Invoke();
            latch.SetValue(editor, false);
        }
        RuleButton Form(string caption) => editor.Form.GetComponentsInChildren<RuleButton>().Single(b => b.Caption.text == caption);
        void OpenTest()
        {
            type.GetMethod("Refresh", flags).Invoke(editor, null);
            editor.Rows.GetChild(2).GetComponent<RuleButton>().onClick.Invoke();
        }
        type.GetMethod("Refresh", flags).Invoke(editor, null);
        Canvas.ForceUpdateCanvases();
        RuleButton Cell(int index) => editor.Rows.GetChild(index).GetComponent<RuleButton>();
        var plus = Cell(3);
        void Point(float x, float delta)
        {
            var local = Cell(2).image.rectTransform.anchoredPosition + new Vector2(x, -23);
            var screen = RectTransformUtility.WorldToScreenPoint(null, editor.Rows.TransformPoint(local));
            type.GetMethod("UpdateConditionButtons", flags).Invoke(editor, new object[] { screen, delta });
        }
        float ClosedX() => Cell(4).image.rectTransform.anchoredPosition.x;
        Check(!plus.gameObject.activeSelf && ClosedX() == 99, "Initially collapsed condition button");
        Point(66, 0.2f);
        Check(!plus.gameObject.activeSelf, "Hovering over actions does not expand");
        Point(20, 0.08f);
        Check(plus.gameObject.activeSelf && ClosedX() > 99 && ClosedX() < 149, "Animated opening");
        Point(48, 0.1f);
        Point(70, 0.2f);
        Check(ClosedX() == 149 && plus.gameObject.activeSelf, "Cross gap and hold on plus");
        Point(140, 0.2f);
        Check(!plus.gameObject.activeSelf && ClosedX() == 99, "Collapse on leave");
        Point(20, 0.2f);
        Check(plus.image.color == Cell(6).image.color && plus.image.rectTransform.sizeDelta == Cell(6).image.rectTransform.sizeDelta &&
            plus.image.rectTransform.anchoredPosition == Cell(2).image.rectTransform.anchoredPosition + Vector2.right * 50 &&
            Cell(4).Caption.text == "то", "Second-condition plus immediately after test, same style as action plus");
        Click(plus);
        Check(line.Paired && line.Second.Kind == BlockKind.Signal && line.Valid(book), "Automatic second signal");
        OpenTest();
        Check(Cell(3).Caption.text == "и" && Cell(5).Caption.text == "то" && editor.Rows.childCount == 9,
            "Two conditions have no third plus");
        Click(Form("Удалить условие"));
        Check(!line.Paired && line.Test.Kind == BlockKind.Signal, "Retain second after removing first");
        type.GetMethod("Refresh", flags).Invoke(editor, null);
        Canvas.ForceUpdateCanvases();
        Point(20, 0.2f);
        Cell(3).onClick.Invoke();
        var choices = editor.Options.GetComponentsInChildren<RuleButton>();
        Check(choices.All(o => o.Caption.text != "Сигнал"), "No second signal choice");
        Click(choices.Single(o => o.Caption.text == "Получил урон"));
        Check(line.Paired && line.Predicate.Kind == BlockKind.Damaged && line.Valid(book), "Signal first");
        var saved = JsonUtility.FromJson<RuleBook>(JsonUtility.ToJson(book));
        Check(saved.Programs[0].Lines[0].Predicate.Kind == BlockKind.Damaged, "Second condition persistence");
        saved.Place(Vector2.zero, 10001);
        var parsed = (RuleBook)type.GetMethod("ParseBook", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { JsonUtility.ToJson(saved), false });
        Check(parsed.Points.All(m => !m.IsRobot) && parsed.Points.Any(m => m.ObjectId == 999),
            "Do not bind last round's robot slot on load");

        var pins = (System.Collections.Generic.Dictionary<Waypoint, RuleButton>)type.GetField("pins", flags).GetValue(editor);
        var pin = (RectTransform)pins.Values.First().transform;
        var center = new Vector2(editor.Pins.rect.width * .5f, -editor.Pins.rect.height * .5f);
        Vector2 Separate(Waypoint marker) => (Vector2)type.GetMethod("SeparatePin", flags)
            .Invoke(editor, new object[] { marker, center, true });
        Check(Vector2.Distance(Separate(pins.Keys.First()), Separate(pins.Keys.Last())) >= 33, "Overlapping pins separate");
        foreach (float units in new[] { 10f, 20f, 80f })
        {
            type.GetMethod("LayoutRobotPin", flags).Invoke(editor, new object[] { pin, Vector2.zero, units });
            Check(pin.anchoredPosition == Vector2.zero && pin.localScale.x <= 1 / 1.3f &&
                pin.rect.width * pin.localScale.x <= units * 1.151f, "Centered, zoom-limited robot pin");
        }

        const BindingFlags stat = BindingFlags.Static | BindingFlags.NonPublic;
        var pulse = typeof(MatchControlsView).GetMethod("PulsePosition", stat);
        Vector2 At(float t) => (Vector2)pulse.Invoke(null, new object[] { Vector2.zero, Vector2.left * 24, t });
        Check(At(0) == Vector2.zero && At(0.2f).x < 0 && At(0.2f).y == 0 &&
            At(0.85f).y < At(0.5f).y, "Launch from body along heading, then rise");
        var hand = new Rect(300, 150, 336, 84);
        var tray = (Rect)typeof(MatchControlsView).GetMethod("SignalTray", stat).Invoke(null, new object[] { hand });
        Rect Button(int i) => (Rect)typeof(MatchControlsView).GetMethod("SignalButton", stat).Invoke(null, new object[] { tray, i });
        Check(tray.xMax < hand.xMin && tray.y == hand.y && tray.height == hand.height, "Signal tray alignment");
        for (int i = 0; i < 6; i++)
        {
            var button = Button(i);
            Check(tray.Contains(button.min) && tray.Contains(button.max) && button.width == button.height &&
                button.x == Button(i % 3).x && button.y == Button(i / 3 * 3).y, "3 by 2 square buttons");
            for (int j = 0; j < i; j++) Check(!button.Overlaps(Button(j)), "Distinct signal targets");
        }

        using var field = new World("Object marker lifetime");
        var previousWorld = World.DefaultGameObjectInjectionWorld;
        try
        {
            World.DefaultGameObjectInjectionWorld = field;
            var manager = field.EntityManager;
            Entity Spawn()
            {
                var bot = manager.CreateEntity(typeof(RobotIdentity), typeof(ObjectReferenceId), typeof(LocalTransform));
                manager.SetComponentData(bot, new ObjectReferenceId { Value = 10006 });
                return bot;
            }

            var first = Spawn();
            var marker = book.Place(Vector2.zero, 10006);
            typeof(Waypoint).GetField("Bound", flags).SetValue(marker, first);
            latch.SetValue(editor, true);
            type.GetMethod("RebuildPins", flags).Invoke(editor, null);
            var update = type.GetMethod("UpdateObjectMarks", flags);
            update.Invoke(editor, null);
            Check(book.Find(marker.Id) == marker, "Live robot keeps its marker");
            manager.DestroyEntity(first);
            Spawn();
            update.Invoke(editor, null);
            Check(book.Find(marker.Id) == null && !editor.Pins.GetComponentsInChildren<RuleButton>()
                .Any(b => b.Caption.text == marker.Name), "Reusing deployment slot never recovers a dead robot's marker");
        }
        finally
        {
            latch.SetValue(editor, false);
            World.DefaultGameObjectInjectionWorld = previousWorld;
        }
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
        Start(12);
        Check(!(bool)Invoke("PlaceAt", Center(14), false) && actions[0] == wait, "Preview only");
        Check(!(bool)Invoke("PlaceAt", Center(2), true) && actions[0] == wait, "Do not move to a different condition");
        Cancel();
        Start(12);
        Check((bool)Invoke("PlaceAt", Center(14), true) && actions[2] == wait, "Move to end of action list");
        Cancel();
        var fallback = program.Lines[1];
        Start(7);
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
        em.AddComponentData(robot, new RobotMotion { Radius = 1.1f });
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
        em.AddComponentData(robot, new RobotAttack { Paint = 10, Cost = 1 });
        em.SetComponentData(robot, LocalTransform.Identity);
        var react = new RuleLine { Test = new RuleBlock(BlockKind.Nearby) };
        react.Actions.Add(new RuleBlock(BlockKind.Move, react.Test) { Target = RuleTarget.Condition, Amount = 2 });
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

        react.Test.MinimumDistance = true;
        react.Test.Amount = 4;
        execution.SetProgram(RuleCompiler.Compile(plan, book));
        system.Update();
        Check(!execution.Waiting, "Minimum range excludes nearer robots");
        react.Test.Amount = 3;
        execution.SetProgram(RuleCompiler.Compile(plan, book));
        system.Update();
        Check(execution.Waiting, "Minimum includes boundary");
        react.Test.MinimumDistance = false;
        em.DestroyEntity(enemy);
        react.Test.Target = RuleTarget.Ally;
        react.Actions.RemoveAt(1);
        execution.SetProgram(RuleCompiler.Compile(plan, book));
        system.Update();
        Check(execution.Waiting && em.GetComponentData<NavigateIntent>(robot).Target == ally, "Nearest ally, not self or building");
        execution.Waiting = false;
        em.SetComponentData(robot, new RobotAttack { Paint = 10, Cost = 1 });
        var heading = quaternion.RotateZ(1.2f);
        em.SetComponentData(robot, LocalTransform.FromPositionRotation(float3.zero, heading));
        react.Test = new RuleBlock(BlockKind.Always);
        react.Actions.Clear();
        react.Actions.Add(new RuleBlock(BlockKind.Shoot) { Target = RuleTarget.Forward });
        execution.SetProgram(RuleCompiler.Compile(plan, book));
        system.Update();
        Check(em.GetComponentData<RobotAttack>(robot).FireRequested && !execution.Waiting &&
            math.all(em.GetComponentData<LocalTransform>(robot).Rotation.value == heading.value), "Shoot forward without target");
        var drive = new RuleBlock(BlockKind.Move);
        drive.SetTarget(RuleTarget.Forward);
        drive.WholePath = true;
        Check(drive.Amount == 1 && drive.Valid(book, react.Test), "Forward for one second by default");
        drive.Amount = 0;
        Check(!drive.Valid(book, react.Test), "No zero second moves");
        drive.Amount = 2;
        react.Actions.Clear();
        react.Actions.Add(drive);
        react.Actions.Add(new RuleBlock(BlockKind.Stop));
        execution.SetProgram(RuleCompiler.Compile(plan, book));
        em.SetComponentEnabled<NavigateIntent>(robot, false);
        em.SetComponentEnabled<TurnIntent>(robot, false);
        em.SetComponentEnabled<MoveIntent>(robot, false);
        em.SetComponentData(robot, new RobotMotion { Speed = 4, AccelerationTime = 0.1f, BrakingTime = 0.1f });
        var moveSystem = world.GetOrCreateSystemManaged<MoveIntentSystem>();
        var resultSystem = world.GetOrCreateSystemManaged<RobotActionResultSystem>();
        var complete = world.GetOrCreateSystemManaged<ProgramActionCompletionSystem>();
        world.SetTime(new TimeData(1, 0.25f));
        system.Update();
        var intent = em.GetComponentData<MoveIntent>(robot);
        Check(execution.Waiting && em.IsComponentEnabled<MoveIntent>(robot) &&
            intent.Limit == Sprint2.Programming.Model.Commands.MoveLimit.Seconds && intent.Amount == 2 &&
            !em.IsComponentEnabled<NavigateIntent>(robot), "Timed movement without navigation");
        for (int tick = 0; tick < 8; tick++)
        {
            moveSystem.Update();
            var velocity = em.GetComponentData<PhysicsVelocity>(robot).Linear;
            Check(math.dot(velocity, math.rotate(heading, new float3(0, -1, 0))) > 0, "Move along heading");
            resultSystem.Update();
            complete.Update();
            Check(execution.Waiting == (tick < 7), "Duration in seconds");
        }
        Check(math.lengthsq(em.GetComponentData<PhysicsVelocity>(robot).Linear) == 0, "Stop at the end of time");
        system.Update();
        Check(execution.Stopped, "Next command after timed movement");
    }

    public static string RunCommands()
    {
        Check(!EditorApplication.isPlaying, "Edit Mode only");
        CheckCommands();
        return "PASS: command execution, coalesced signals, paths, combat and marker lifetime";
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
        Check(!sight.Valid(book), "No position from a robot sight");
        sight.Test = new RuleBlock(BlockKind.Enemy) { Target = RuleTarget.Point, Point = trigger.Id };
        trigger.Position = Vector2.right * 6;
        Set(sender, sight);
        runner.Update();
        em.SetComponentData(other, LocalTransform.FromPosition(new float3(7, 0, 0)));
        Set(robot, receive);
        runner.Update();
        Check(Going(6) && em.GetComponentData<NavigateIntent>(robot).FixedPoint, "Share detected position");
        send.Target = RuleTarget.Condition;
        sight.Test = new RuleBlock(BlockKind.Enemy);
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
        send.Mode = SignalMode.On;
        send.Target = RuleTarget.SelfPosition;
        em.SetComponentData(sender, LocalTransform.FromPosition(new float3(11, 12, 0)));
        Set(sender, Always(send, new RuleBlock(BlockKind.Stop)));
        runner.Update();
        em.SetComponentData(sender, LocalTransform.Identity);
        Set(robot, receive);
        runner.Update();
        Check(Going(11) && em.GetComponentData<NavigateIntent>(robot).Point.y == 12, "Snapshot sender position");
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var senderState = em.GetComponentObject<ProgramExecution>(sender);
        Check((uint)typeof(ProgramExecution).GetField("SignalSequence", flags).GetValue(senderState) > 0 &&
            (SignalColor)typeof(ProgramExecution).GetField("SentColor", flags).GetValue(senderState) == SignalColor.Blue,
            "Signal feedback event");
        bool On(int player) => (bool)typeof(ProgramExecutorSystem).GetMethod("SignalOn", flags)
            .Invoke(runner, new object[] { player, SignalColor.Blue });
        void Toggle() => typeof(ProgramExecutorSystem).GetMethod("ToggleSignal", flags)
            .Invoke(runner, new object[] { 0, SignalColor.Blue });
        Check(On(0) && !On(1), "Player signal state");
        var whenOff = new RuleLine
        {
            Test = new RuleBlock(BlockKind.Always),
            Second = new RuleBlock(BlockKind.Signal) { Mode = SignalMode.Off, Signal = SignalColor.Blue },
            Actions = { new RuleBlock(BlockKind.Stop) }
        };
        Set(robot, whenOff);
        Set(other, whenOff);
        runner.Update();
        Check(!state.Stopped && em.GetComponentObject<ProgramExecution>(other).Stopped, "Off condition per player and as second condition");
        Set(other);
        Toggle();
        Set(sender, Always(send));
        Set(robot, receive);
        runner.Update();
        world.SetTime(new TimeData(3.2, 0.016f));
        runner.Update();
        Check(!On(0) && !state.Waiting, "Manual off overrides robot signal briefly");
        world.SetTime(new TimeData(3.4, 0.016f));
        runner.Update();
        Check(On(0) && state.Waiting, "Robot signal resumes");
        Toggle();
        Toggle();
        Set(sender);
        Set(robot, new RuleLine { Test = receive.Test, Actions = { new RuleBlock(BlockKind.Stop) } });
        runner.Update();
        Check(On(0) && !On(1) && state.Stopped, "Manual on activates matching condition");
        Set(robot, receive);
        runner.Update();
        Check(!state.Waiting, "Manual activation does not resend a stale position");
        world.SetTime(new TimeData(3, 0.016f));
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

        var pulse = new RuleBlock(BlockKind.SendSignal) { Target = RuleTarget.SelfPosition };
        Check(pulse.Mode == SignalMode.Pulse, "Default impulse mode");
        var listen = new RuleLine
        {
            Test = new RuleBlock(BlockKind.Signal),
            Second = new RuleBlock(BlockKind.Enemy),
            Actions = { new RuleBlock(BlockKind.Move) { Target = RuleTarget.Signal } }
        };
        var friend = AddRobot(0);
        Set(robot, listen, Always(new RuleBlock(BlockKind.Wait)));
        Set(friend, listen);
        Set(other, listen);
        Set(sender, Always(pulse, pulse, new RuleBlock(BlockKind.Stop)));
        em.SetComponentData(sender, LocalTransform.FromPosition(new float3(2, 0, 0)));
        runner.Update();
        em.SetComponentData(sender, LocalTransform.FromPosition(new float3(5, 0, 0)));
        runner.Update();
        Check(em.IsComponentEnabled<NavigateIntent>(friend) && !em.IsComponentEnabled<NavigateIntent>(other) &&
            !state.Waiting, "Independent impulse delivery, team isolation, busy receiver");
        world.SetTime(new TimeData(8, 0.016f));
        runner.Update();
        runner.Update();
        Check(Going(2), "First impulse retained during wait");
        Arrive();
        runner.Update();
        Check(!Going(5), "A busy receiver drops a duplicate impulse");
        Set(friend);
        Set(other);
        Set(robot, listen);
        runner.Update();
        Check(!state.Waiting, "New program cannot receive previous impulses");

        var off = new RuleLine
        {
            Test = new RuleBlock(BlockKind.Signal) { Mode = SignalMode.Off },
            Actions = { new RuleBlock(BlockKind.Stop) }
        };
        Set(robot, off, Always(new RuleBlock(BlockKind.Wait)));
        state.Waiting = true;
        Set(sender, Always(pulse, new RuleBlock(BlockKind.Stop)));
        runner.Update();
        state.Waiting = false;
        runner.Update();
        Check(!state.Stopped, "A pending pulse makes off false once");
        world.SetTime(new TimeData(10, 0.016f));
        runner.Update();
        runner.Update();
        Check(state.Stopped, "Off resumes on next check");

        var switched = new RuleLine
        {
            Test = new RuleBlock(BlockKind.Always),
            Second = new RuleBlock(BlockKind.Signal) { Mode = SignalMode.Switched, Signal = SignalColor.Green },
            Actions = { new RuleBlock(BlockKind.SendSignal) { Mode = SignalMode.Off, Signal = SignalColor.Orange } }
        };
        var counter = typeof(ProgramExecution).GetField("SignalSequence", flags);
        uint Count(Entity e) => (uint)counter.GetValue(em.GetComponentObject<ProgramExecution>(e));
        void Green() => typeof(ProgramExecutorSystem).GetMethod("ToggleSignal", flags)
            .Invoke(runner, new object[] { 0, SignalColor.Green });
        void Publish(SignalMode mode) => Set(sender, Always(new RuleBlock(BlockKind.SendSignal)
            { Mode = mode, Signal = SignalColor.Green, Amount = 1 }, new RuleBlock(BlockKind.Stop)));
        void Tick(int times)
        {
            for (int i = 0; i < times; i++) runner.Update();
        }
        Set(sender);
        Set(robot, switched);
        Set(other, switched);
        uint initial = Count(robot), opponent = Count(other);
        Tick(2);
        Green();
        Tick(3);
        Check(Count(robot) == initial + 1, "Manual switch on once");
        Green();
        Tick(5);
        Check(Count(robot) == initial + 2, "Manual switch off once");
        world.SetTime(new TimeData(11, 0.016f));
        Publish(SignalMode.On);
        Tick(3);
        Publish(SignalMode.Off);
        Tick(4);
        Publish(SignalMode.Off);
        Tick(4);
        Check(Count(robot) == initial + 4, "Robot on and off once despite repeated off");
        Publish(SignalMode.Timed);
        Tick(3);
        world.SetTime(new TimeData(12, 0.016f));
        Tick(4);
        Check(Count(robot) == initial + 6, "Timer activation and expiry once");
        state.Waiting = true;
        Publish(SignalMode.Pulse);
        Tick(3);
        Publish(SignalMode.Pulse);
        Tick(3);
        Check(Count(robot) == initial + 6, "Switch events wait for condition checks");
        state.Waiting = false;
        Tick(8);
        Check(Count(robot) == initial + 7 && Count(other) == opponent, "Duplicate coalesced, own team only");
        Publish(SignalMode.Pulse);
        Tick(4);
        Check(Count(robot) == initial + 8, "Fresh pulse accepted after handling");
        Set(other);
        Set(robot);
        world.SetTime(new TimeData(8, 0.016f));

        var match = em.CreateEntity(typeof(MatchState));
        em.SetComponentData(match, new MatchState { Running = true });
        em.AddBuffer<CombatEvent>(match);
        var health = world.GetOrCreateSystemManaged<CombatHealthSystem>();
        em.AddComponentData(other, new ColorAffiliation { Color = AffiliationColor.Red });
        em.AddComponentData(other, new CombatHealth { Current = 7, Maximum = 8, HitAt = 8 });
        var damage = new RuleLine
        {
            Test = new RuleBlock(BlockKind.Damaged),
            Actions = { new RuleBlock(BlockKind.Move) { Target = RuleTarget.Condition } }
        };
        Check(damage.Test.Target == RuleTarget.Ally && damage.Test.Amount == 0, "Default own, anywhere");
        Set(robot, damage);
        damage.Test.Target = RuleTarget.Enemy;
        damage.Test.Amount = 6;
        Set(friend, damage);
        damage.Test.Amount = 7;
        damage.Second = receive.Test;
        Set(sender, damage);
        health.Update();
        runner.Update();
        Check(!state.Waiting && !em.IsComponentEnabled<NavigateIntent>(friend), "Damage team and distance filters");
        Check(em.IsComponentEnabled<NavigateIntent>(sender) && em.GetComponentData<NavigateIntent>(sender).Target == other,
            "Combined damage and signal, reference to injured robot");
        Set(robot, damage);
        runner.Update();
        Check(!state.Waiting, "Damage event not replayed");
        var watched = book.Place(Vector2.right * 7, 10123);
        typeof(Waypoint).GetField("Bound", flags).SetValue(watched, other);
        var death = new RuleLine
        {
            Test = new RuleBlock(BlockKind.Died) { Target = RuleTarget.Point, Point = watched.Id, Amount = 7 },
            Actions = { new RuleBlock(BlockKind.Stop) }
        };
        Check(!death.Allows(damage.Actions[0], RuleTarget.Condition, book), "No reference from death");
        Set(robot, death);
        Set(friend, Always(new RuleBlock(BlockKind.Turn) { Target = RuleTarget.Point, Point = watched.Id }));
        Set(sender);
        runner.Update();
        Check(!state.Stopped, "Wait for death");
        em.SetComponentData(other, new CombatHealth { Current = 0, HitAt = 8 });
        health.Update();
        book.Points.Remove(watched);
        runner.Update();
        Check(state.Stopped && double.IsNegativeInfinity(state.LostAt), "Death condition after marker cleanup");
        Check(em.GetComponentObject<ProgramExecution>(friend).LostAt == 8, "Missing marked robot stops regular program");

        var temporary = book.Place(Vector2.right);
        Set(robot, Always(new RuleBlock(BlockKind.Move) { Target = RuleTarget.Point, Point = temporary.Id }));
        runner.Update();
        Check(Going(1), "Moving before marker removal");
        book.Points.Remove(temporary);
        runner.Update();
        Check(state.Stopped && state.LostAt == 8 && state.LastActionResult == "Цель не определена" &&
            !em.IsComponentEnabled<NavigateIntent>(robot), "Removed position halts with notification");
        var live = book.Place(Vector2.zero, 10005);
        em.AddComponentData(friend, new ObjectReferenceId { Value = 10005 });
        var linked = book.AddPath(new() { new RouteVertex { Marker = live.Id }, new RouteVertex { Position = Vector2.up } });
        Set(robot, Always(new RuleBlock(BlockKind.Patrol) { Point = linked.Id }));
        runner.Update();
        book.Points.Remove(live);
        runner.Update();
        Check(state.Stopped && state.LostAt == 8 && em.Exists(friend), "Deleting a live route reference stops the robot");
    }
}

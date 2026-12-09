using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sprint2.Presentation.Tutorial;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class TutorialPracticeUiChecks
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string PanelPath = "Assets/Game/Presentation/Tutorial/Prefabs/TutorialPanel.prefab";

    public static string Run()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");
        var errors = new List<string>();
        void Record(string message, string trace, LogType type)
        {
            if (type is LogType.Error or LogType.Exception or LogType.Assert) errors.Add(message);
        }
        GameObject root = null;
        Application.logMessageReceived += Record;
        try
        {
            root = PrefabUtility.LoadPrefabContents(PanelPath);
            var panel = root.GetComponent<TutorialPanel>();
            Require(panel != null && panel.Practice != null && panel.Practice.transform.IsChildOf(root.transform),
                "Saved TutorialPanel has no Practice binding. Run Prepare Tutorial first.");
            Require(!root.activeSelf, "Saved panel must remain closed by default.");
            foreach (var selectable in root.GetComponentsInChildren<Selectable>(true))
                Require(selectable.navigation.mode == Navigation.Mode.None, selectable.name + " can capture unrelated keyboard navigation.");
            Require(panel.BodyScroll.verticalScrollbar != null
                && panel.BodyScroll.verticalScrollbar.handleRect != null
                && panel.BodyScroll.verticalScrollbar.direction == Scrollbar.Direction.BottomToTop,
                "Saved body needs a usable vertical scrollbar. Run Prepare Tutorial first.");

            // Only the tutorial panel is loaded: no shell, game editor, Blockly workspace or ECS world.
            root.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            root.SetActive(true);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;

            var intro = new TutorialPracticeState();
            var shooter = Begin(TutorialExercise.Shooter, 2, "Стрелок (2)");
            var route = CompletedRoute();
            foreach (var state in new[] { intro, shooter, route })
            {
                CheckLayout(panel, state, new Vector2(330, 664), false);
                CheckLayout(panel, state, new Vector2(1280, 240), true);
                CheckLayout(panel, state, new Vector2(800, 240), true);
                CheckLayout(panel, state, new Vector2(640, 240), true);
                CheckLayout(panel, state, new Vector2(600, 340), true);
            }
            CheckPresentation(panel, intro, shooter, route);
            CheckScrollRetention(panel, shooter);
            CheckReturnToPages(panel, route);
        }
        finally
        {
            try { if (root != null) PrefabUtility.UnloadPrefabContents(root); }
            finally { Application.logMessageReceived -= Record; }
        }
        Require(errors.Count == 0, "Unity logged errors: " + string.Join(" | ", errors));
        return "PASS: Practice binding/navigation and saved scrollbar; intro, active and completed states; five panel sizes with readable body height, tools row and caption fit; scrollable hints; page/example restoration including disabled Next; stable scroll on unchanged observations. No Play Mode or Blockly fixture.";
    }

    private static void CheckLayout(TutorialPanel panel, TutorialPracticeState state, Vector2 size, bool compact)
    {
        var rect = (RectTransform)panel.transform;
        rect.sizeDelta = size;
        panel.SetCompact(compact);
        Call(panel, "ShowPractice", state);
        Rebuild(panel);
        Require(panel.BodyScroll.viewport.rect.height >= 100,
            "Practice leaves fewer than 100 pixels for instructions at " + size);
        Require(Inside(rect.rect, Bounds(rect, panel.BodyScroll.viewport)), "Body viewport escapes panel at " + size);
        var scrollbar = (RectTransform)panel.BodyScroll.verticalScrollbar.transform;
        Require(Inside(rect.rect, Bounds(rect, scrollbar))
            && !Bounds(rect, scrollbar).Overlaps(Bounds(rect, panel.BodyScroll.viewport)),
            "Scrollbar escapes panel or covers instructions at " + size);
        var buttons = panel.GetComponentsInChildren<Button>(true).Where(button => button.gameObject.activeInHierarchy).ToArray();
        foreach (var button in buttons)
        {
            var bounds = Bounds(rect, (RectTransform)button.transform);
            Require(Inside(rect.rect, bounds), button.name + " escapes panel at " + size);
            var label = button.GetComponentInChildren<Text>(true);
            Require(label != null && label.preferredHeight <= label.rectTransform.rect.height + 0.5f,
                button.name + " caption is clipped at " + size + ": " + label?.text);
            Require(!bounds.Overlaps(Bounds(rect, panel.BodyScroll.viewport)), button.name + " overlaps instructions at " + size);
        }
        for (int i = 0; i < buttons.Length; i++)
            for (int j = i + 1; j < buttons.Length; j++)
                Require(!Bounds(rect, (RectTransform)buttons[i].transform).Overlaps(Bounds(rect, (RectTransform)buttons[j].transform)),
                    buttons[i].name + " overlaps " + buttons[j].name + " at " + size);
        var tools = new[] { panel.Examples, panel.Practice, panel.Restart }
            .Select(button => Bounds(rect, (RectTransform)button.transform)).ToArray();
        Require(tools.All(bounds => bounds.width >= 80) && Mathf.Abs(tools[0].center.y - tools[1].center.y) < 0.1f
            && Mathf.Abs(tools[1].center.y - tools[2].center.y) < 0.1f
            && tools[0].xMax < tools[1].xMin && tools[1].xMax < tools[2].xMin,
            "Examples/Practice/Restart are not three readable buttons in one row at " + size);
    }

    private static void CheckPresentation(TutorialPanel panel, TutorialPracticeState intro,
        TutorialPracticeState shooter, TutorialPracticeState route)
    {
        Call(panel, "ShowPractice", intro);
        Require(!panel.Next.gameObject.activeSelf && panel.Back.interactable && Caption(panel.Back) == "К шагам",
            "Practice introduction exposes retry or disables return.");
        Require(panel.Body.text.Contains("новую вкладку") && panel.Body.text.Contains("Common")
            && panel.Body.text.Contains("start") && panel.Body.text.Contains("update"), "Introduction lost setup or program profiles.");
        foreach (var state in new[] { shooter, route })
        {
            Call(panel, "ShowPractice", state);
            Require(panel.Body.text.StartsWith(state.Body) && panel.Body.text.Contains(state.Hint)
                && panel.Status.text == state.Hint
                && panel.Progress.text == $"Проверки: {state.CompletedSteps} / {state.TotalSteps}",
                "Practice UI does not show the current checklist/hint/progress.");
            Require(panel.Next.gameObject.activeSelf && Caption(panel.Next) == "Повторить"
                && Caption(panel.Shooter) == "Начать «Стрелок»" && Caption(panel.Route) == "Начать «Обход»",
                "Exercise actions have incorrect captions or visibility.");
        }
        Require(panel.Title.text == "Практика: Короткий обход" && panel.Progress.text.EndsWith("5 / 5"),
            "Completed route presentation is incorrect.");
        var interrupted = Begin(TutorialExercise.Shooter, 4, "Стрелок (3)");
        interrupted.Interrupt("Длинная причина остановки: " + new string('я', 180) + ". Нажми «Повторить» и назначь вкладку заново.");
        Call(panel, "ShowPractice", interrupted);
        Require(panel.Body.text.Contains(interrupted.Hint), "A long interruption reason is available only in the clipped status label.");
    }

    private static void CheckScrollRetention(TutorialPanel panel, TutorialPracticeState state)
    {
        ((RectTransform)panel.transform).sizeDelta = new Vector2(800, 240);
        panel.SetCompact(true);
        Call(panel, "ShowPractice", state);
        Rebuild(panel);
        Require(panel.BodyScroll.content.rect.height > panel.BodyScroll.viewport.rect.height + 1,
            "Scroll retention fixture is not scrollable.");
        panel.BodyScroll.verticalNormalizedPosition = 0.37f;
        float before = panel.BodyScroll.verticalNormalizedPosition;
        for (int i = 0; i < 3; i++) { Call(panel, "ShowPractice", state); Rebuild(panel); }
        Require(Mathf.Abs(panel.BodyScroll.verticalNormalizedPosition - before) < 0.01f,
            "An unchanged practice observation reset the reader's scroll position.");
    }

    private static void CheckReturnToPages(TutorialPanel panel, TutorialPracticeState state)
    {
        Call(panel, "ShowPractice", state);
        panel.Next.interactable = false; // The controller disables retry during round results.
        Call(panel, "ShowPage", 0, false, false);
        Require(panel.Next.gameObject.activeSelf && panel.Next.interactable && Caption(panel.Next) == "Далее"
            && !panel.Back.interactable && Caption(panel.Back) == "Назад", "Leaving practice left manual navigation disabled or relabelled.");
        Require(Caption(panel.Shooter) == "Добавить «Стрелок»" && Caption(panel.Route) == "Добавить «Обход»"
            && !panel.Shooter.gameObject.activeSelf && !panel.Route.gameObject.activeSelf,
            "Ordinary pages retained practice start actions.");
        Call(panel, "ShowPage", 2, true, false);
        Require(!panel.Next.gameObject.activeSelf && Caption(panel.Examples) == "К шагам"
            && panel.Shooter.gameObject.activeSelf && panel.Route.gameObject.activeSelf, "Examples mode was not restored.");
        Call(panel, "ShowPractice", state);
        var pages = (Array)typeof(TutorialController).Assembly.GetType("Sprint2.Presentation.Tutorial.TutorialPages")
            .GetField("Steps", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        Call(panel, "ShowPage", pages.Length - 1, false, false);
        Require(panel.Next.interactable && Caption(panel.Next) == "Завершить" && Caption(panel.Examples) == "Примеры",
            "Final page retained practice navigation.");
    }

    private static TutorialPracticeState Begin(TutorialExercise exercise, int slot, string name)
    {
        var state = new TutorialPracticeState();
        state.Begin(exercise, slot, name, Frame(0));
        return state;
    }

    private static TutorialPracticeState CompletedRoute()
    {
        var state = Begin(TutorialExercise.Route, 3, "Короткий обход");
        var robot = new PracticeRobotSample { RobotKey = 1, Program = new object(), ProgramSlot = 3,
            IsCommon = true, ProgramKind = PracticeProgramKind.Route, InDefaultState = true, IsWaitStep = true };
        state.Observe(Frame(1, robot));
        state.Observe(Frame(2.1, robot));
        Require(state.Status == TutorialPracticeStatus.Completed, "Completed route fixture did not reach completion.");
        return state;
    }

    private static PracticeFrame Frame(double time, params PracticeRobotSample[] robots) =>
        new PracticeFrame { Ready = true, Running = true, Round = 1, Time = time, Robots = robots };

    private static void Rebuild(TutorialPanel panel)
    {
        var rect = (RectTransform)panel.transform;
        rect.ForceUpdateRectTransforms();
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        Canvas.ForceUpdateCanvases();
    }

    private static Rect Bounds(RectTransform parent, RectTransform child)
    {
        var corners = new Vector3[4];
        child.GetWorldCorners(corners);
        var points = corners.Select(corner => (Vector2)parent.InverseTransformPoint(corner)).ToArray();
        return Rect.MinMaxRect(points.Min(point => point.x), points.Min(point => point.y),
            points.Max(point => point.x), points.Max(point => point.y));
    }

    private static bool Inside(Rect outer, Rect inner) => inner.xMin >= outer.xMin - 0.1f
        && inner.yMin >= outer.yMin - 0.1f && inner.xMax <= outer.xMax + 0.1f && inner.yMax <= outer.yMax + 0.1f;
    private static string Caption(Button button) => button.GetComponentInChildren<Text>(true).text;
    private static void Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Hidden).Invoke(target, args);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

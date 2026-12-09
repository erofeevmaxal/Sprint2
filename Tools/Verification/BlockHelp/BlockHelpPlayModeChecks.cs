using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sprint2.Presentation.Simulation;
using Sprint2.Presentation.Tutorial;
using Sprint2.Programming;
using Sprint2.Programming.Help;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

// Invoke Start, then poll Inspect. Stop cancels and restores state. No synthetic mouse/keyboard events.
public static class BlockHelpPlayModeChecks
{
    private const string Session = "Sprint2.BlockHelp.PlayModeChecks";

    public static object Start()
    {
        (AppDomain.CurrentDomain.GetData(Session) as Func<string, object>)?.Invoke("stop");
        var probe = new Probe();
        AppDomain.CurrentDomain.SetData(Session, new Func<string, object>(probe.Handle));
        return probe.Handle("start");
    }

    public static object Inspect() => Existing()("inspect");
    public static object Stop() => Existing()("stop");
    private static Func<string, object> Existing() => AppDomain.CurrentDomain.GetData(Session) as Func<string, object>
        ?? throw new InvalidOperationException("Call Start in a loaded Main scene in Play Mode first.");

    private sealed class Probe
    {
        private readonly BlockHelpController help;
        private readonly TutorialController tutorial;
        private readonly Dictionary<Behaviour, bool> enabled;
        private readonly Dictionary<string, int?> tutorialPrefs = new();
        private readonly bool tutorialWasOpen, favoritesExisted, oldOnlyFavorites, oldPractice, oldExamples;
        private readonly string oldFavorites, oldSearch, oldSelected, oldFeedback;
        private readonly int oldCategory, oldPage;
        private readonly TutorialPracticeState practiceState;
        private readonly List<string> passed = new();
        private Vector2 contentMin, contentMax, warningMin, warningMax;
        private Vector2 tutorialMin, tutorialMax, tutorialWarningMin, tutorialWarningMax;
        private int phase, frame = -1, closedFrame;
        private double deadline;
        private bool listening, restored;
        private string status = "NEW", error;

        internal Probe()
        {
            Require(EditorApplication.isPlaying && !EditorApplication.isPaused, "Use unpaused Play Mode.");
            help = UnityEngine.Object.FindFirstObjectByType<BlockHelpController>();
            Require(help != null && help.Editor.IsInitialized && !help.IsOpen,
                "Wait for Main/editor initialization and close the guide before Start.");
            tutorial = help.Tutorial;
            Require(tutorial != null && EventSystem.current != null, "Tutorial/EventSystem is missing.");
            tutorialWasOpen = tutorial.IsOpen;
            oldPage = Read<int>(tutorial, "page");
            oldPractice = Read<bool>(tutorial, "practice");
            oldExamples = Read<bool>(tutorial, "examples");
            oldFeedback = Read<string>(tutorial, "feedback");
            practiceState = tutorial.PracticeState;
            foreach (string suffix in new[] { "Version", "Page", "Completed" })
            {
                string key = "Sprint2.Tutorial." + suffix;
                tutorialPrefs[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;
            }
            favoritesExisted = PlayerPrefs.HasKey(BlockHelpPreferences.Key);
            oldFavorites = PlayerPrefs.GetString(BlockHelpPreferences.Key, "");
            oldSearch = help.Panel.SearchInput.text;
            oldCategory = help.Panel.CategoryDropdown.value;
            oldOnlyFavorites = help.Panel.FavoritesOnly.isOn;
            oldSelected = Read<string>(help, "selectedType");
            enabled = help.GetComponentsInChildren<Behaviour>(true).Where(IsSuspendedType)
                .ToDictionary(component => component, component => component.enabled);
            Require(enabled.Count > 0, "No input components found in the shell.");
        }

        internal object Handle(string command)
        {
            if (command == "start" && status == "NEW")
            {
                status = "RUNNING";
                deadline = EditorApplication.timeSinceStartup + 20;
                EditorApplication.update += Tick;
                listening = true;
            }
            if (command == "stop" && listening) Finish("CANCELLED");
            return new { status, phase, observing = listening, passed = passed.ToArray(), error,
                scope = "Live controller APIs and bound UI callbacks; no physical hover, F1, drag, or gameplay actions." };
        }

        private void Tick()
        {
            try
            {
                Require(EditorApplication.isPlaying && help != null, "Play Mode/scene ended during the check.");
                Require(EditorApplication.timeSinceStartup < deadline, "Timed out after 20 seconds; input may be held or game paused.");
                if (frame == Time.frameCount) return;
                frame = Time.frameCount;
                switch (phase)
                {
                    case 0:
                        tutorial.Close();
                        contentMin = tutorial.Content.offsetMin;
                        contentMax = tutorial.Content.offsetMax;
                        var warning = (RectTransform)help.MatchControls.WarningPanel.transform;
                        warningMin = warning.offsetMin;
                        warningMax = warning.offsetMax;
                        Field(tutorial, "practice").SetValue(tutorial, false);
                        Field(tutorial, "examples").SetValue(tutorial, false);
                        tutorial.Open();
                        Require(tutorial.IsOpen, "Tutorial did not open; wait for the live match.");
                        tutorialMin = tutorial.Content.offsetMin;
                        tutorialMax = tutorial.Content.offsetMax;
                        tutorialWarningMin = warning.offsetMin;
                        tutorialWarningMax = warning.offsetMax;
                        help.Open("unit_shoot");
                        Require(!help.IsOpen, "Open became immediate; it must wait for a later idle frame.");
                        passed.Add("Open is deferred");
                        phase++;
                        break;
                    case 1:
                        if (!help.IsOpen) return;
                        Require(!tutorial.IsOpen, "Guide and tutorial are open together.");
                        CheckRestoredOffsets();
                        Require(ReadProperty<bool>(help.Editor, "HelpInputBlocked")
                            && !ReadProperty<bool>(help.Editor, "CanEditBlocks")
                            && !ReadProperty<bool>(help.Editor, "CanSelectBlocks"), "Editor input leaked through guide.");
                        Require(ReadProperty<bool>(help.MatchControls, "BlockHelpOpen"), "Deployment modal gate is not active.");
                        Require(enabled.Keys.All(component => component != null && !component.enabled), "Direct-input component stayed enabled.");
                        CheckRaycast();
                        passed.Add("Modal gates, component suspension and tutorial offsets");
                        CheckSearchAndFavorites();
                        help.Open(BlockHelpCatalog.All.Last().Type);
                        phase++;
                        break;
                    case 2:
                        if (Read<int>(help, "requestedFrame") >= 0) return;
                        CheckSelectedVisible();
                        help.Close();
                        CheckTutorialContext(false);
                        closedFrame = Time.frameCount;
                        Require(ReadProperty<bool>(help.Editor, "HelpInputBlocked"), "Close-frame input protection is missing.");
                        phase++;
                        break;
                    case 3:
                        if (Time.frameCount <= closedFrame + 1) return;
                        CheckEnabledRestored();
                        passed.Add("Close resumes the same tutorial page and restores input after the release frame");
                        tutorial.Panel.Practice.onClick.Invoke();
                        Require(Read<bool>(tutorial, "practice"), "Practice did not open.");
                        help.Open("unit_wait");
                        phase++;
                        break;
                    case 4:
                        if (!help.IsOpen) return;
                        tutorial.Open();
                        Require(tutorial.IsOpen && !help.IsOpen, "Opening tutorial did not close the guide.");
                        CheckTutorialContext(true);
                        closedFrame = Time.frameCount;
                        phase++;
                        break;
                    case 5:
                        if (Time.frameCount <= closedFrame + 1) return;
                        CheckEnabledRestored();
                        help.Open("unit_wait");
                        phase++;
                        break;
                    case 6:
                        if (!help.IsOpen) return;
                        help.Close();
                        CheckTutorialContext(true);
                        closedFrame = Time.frameCount;
                        phase++;
                        break;
                    case 7:
                        if (Time.frameCount <= closedFrame + 1) return;
                        CheckEnabledRestored();
                        tutorial.Close();
                        CheckRestoredOffsets();
                        passed.Add("Both return directions preserve practice and avoid accumulating layout offsets");
                        help.Open("unit_wait");
                        phase++;
                        break;
                    case 8:
                        if (!help.IsOpen) return;
                        help.Close();
                        Require(!tutorial.IsOpen, "Guide opened from the game unexpectedly resumed tutorial.");
                        tutorial.Open();
                        help.Open("unit_wait");
                        phase++;
                        break;
                    case 9:
                        if (!help.IsOpen) return;
                        help.enabled = false;
                        Require(!help.IsOpen && !tutorial.IsOpen, "Disabling the guide resumed tutorial.");
                        CheckRestoredOffsets();
                        help.enabled = true;
                        closedFrame = Time.frameCount;
                        phase++;
                        break;
                    case 10:
                        if (Time.frameCount <= closedFrame + 1) return;
                        CheckEnabledRestored();
                        passed.Add("Direct guide open and controller disable do not reopen tutorial");
                        Finish("PASS");
                        break;
                }
            }
            catch (Exception exception) { error = exception.ToString(); Finish("FAIL"); }
        }

        private void CheckSearchAndFavorites()
        {
            var panel = help.Panel;
            panel.SearchInput.text = "UNIT_SHOOT";
            Require(panel.CurrentResults.Count > 0 && panel.CurrentResults[0].Type == "unit_shoot", "Bound search did not rank exact type first.");
            Require(BlockHelpCatalog.TryGet("unit_shoot", out var entry) && panel.DetailsTitle.text == entry.Title, "Context article was lost.");
            var preferences = Read<BlockHelpPreferences>(help, "preferences");
            bool wasFavorite = preferences.Contains(entry.Type);
            panel.FavoriteButton.onClick.Invoke();
            var loaded = new BlockHelpPreferences();
            loaded.Load();
            Require(loaded.Contains(entry.Type) != wasFavorite, "Bound favorite button did not persist its change.");
            if (!loaded.Contains(entry.Type)) panel.FavoriteButton.onClick.Invoke();
            panel.FavoritesOnly.isOn = true;
            Require(panel.CurrentResults.Any(result => result.Type == entry.Type)
                && panel.CurrentResults.All(result => preferences.Contains(result.Type)), "Favorites filter leaked other articles.");
            panel.Related[0].onClick.Invoke();
            Require(BlockHelpCatalog.TryGet(entry.Related[0], out var related) && panel.DetailsTitle.text == related.Title
                && panel.SearchInput.text == "" && !panel.FavoritesOnly.isOn, "Related callback failed to select/reset filters.");
            CheckSelectedVisible();
            panel.SearchInput.text = "zz_no_matching_command_123";
            Require(panel.CurrentResults.Count == 0 && panel.EmptyResults.gameObject.activeSelf, "Empty search retained stale results.");
            panel.ClearSearch.onClick.Invoke();
            Require(panel.CurrentResults.Count == BlockHelpCatalog.All.Count && !panel.EmptyResults.gameObject.activeSelf,
                "Clear search did not restore results.");
            passed.Add("Search, related article, persisted favorite/filter and empty-result recovery");
        }

        private void CheckRaycast()
        {
            Canvas.ForceUpdateCanvases();
            var events = EventSystem.current;
            var hits = new List<RaycastResult>();
            foreach (var component in enabled.Keys.Where(component => component is ArenaViewportNavigation || component is ProgrammingCanvasPan))
            {
                if (!component.gameObject.activeInHierarchy) continue;
                var canvas = component.GetComponentInParent<Canvas>();
                var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                var rect = (RectTransform)component.transform;
                var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
                hits.Clear();
                events.RaycastAll(new PointerEventData(events) { position = point }, hits);
                Require(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(help.Panel.transform),
                    "Guide does not intercept pointer over " + component.name);
            }
        }

        private void CheckEnabledRestored()
        {
            Require(!help.IsOpen && !ReadProperty<bool>(help.Editor, "HelpInputBlocked"), "Modal input remained blocked.");
            Require(enabled.All(pair => pair.Key != null && pair.Key.enabled == pair.Value), "Suspended enabled states were not restored.");
        }

        private void CheckTutorialContext(bool practice)
        {
            Require(tutorial.IsOpen && !help.IsOpen && Read<int>(tutorial, "page") == oldPage
                && Read<bool>(tutorial, "practice") == practice && !Read<bool>(tutorial, "examples")
                && ReferenceEquals(tutorial.PracticeState, practiceState), "Tutorial page or practice context was lost.");
            var warning = (RectTransform)help.MatchControls.WarningPanel.transform;
            Require((tutorial.Content.offsetMin - tutorialMin).sqrMagnitude < 0.01f
                && (tutorial.Content.offsetMax - tutorialMax).sqrMagnitude < 0.01f
                && (warning.offsetMin - tutorialWarningMin).sqrMagnitude < 0.01f
                && (warning.offsetMax - tutorialWarningMax).sqrMagnitude < 0.01f,
                "Reopening tutorial applied its content/warning offsets twice.");
        }

        private void CheckSelectedVisible()
        {
            var panel = help.Panel;
            string selected = Read<string>(help, "selectedType");
            int index = panel.CurrentResults.ToList().FindIndex(entry => entry.Type == selected);
            Require(index >= 0, "Selected article is missing from results.");
            var viewport = panel.ListScroll.viewport;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, panel.Results[index].transform);
            Require(bounds.min.y >= viewport.rect.yMin - 0.1f && bounds.max.y <= viewport.rect.yMax + 0.1f,
                "Context article is outside the result viewport.");
        }

        private void CheckRestoredOffsets()
        {
            var warning = (RectTransform)help.MatchControls.WarningPanel.transform;
            Require((tutorial.Content.offsetMin - contentMin).sqrMagnitude < 0.01f
                && (tutorial.Content.offsetMax - contentMax).sqrMagnitude < 0.01f
                && (warning.offsetMin - warningMin).sqrMagnitude < 0.01f
                && (warning.offsetMax - warningMax).sqrMagnitude < 0.01f, "Tutorial content/warning offsets did not restore.");
        }

        private void Finish(string result)
        {
            EditorApplication.update -= Tick;
            listening = false;
            status = result;
            if (restored) return;
            restored = true;
            try
            {
                if (help != null)
                {
                    help.Close();
                    tutorial.Close();
                    help.enabled = true;
                    foreach (var pair in enabled) if (pair.Key != null) pair.Key.enabled = pair.Value;
                    help.Panel.SearchInput.SetTextWithoutNotify(oldSearch);
                    help.Panel.CategoryDropdown.SetValueWithoutNotify(oldCategory);
                    help.Panel.FavoritesOnly.SetIsOnWithoutNotify(oldOnlyFavorites);
                    Field(help, "selectedType").SetValue(help, oldSelected);
                    Field(tutorial, "page").SetValue(tutorial, oldPage);
                    Field(tutorial, "practice").SetValue(tutorial, oldPractice);
                    Field(tutorial, "examples").SetValue(tutorial, oldExamples);
                    if (tutorialWasOpen && EditorApplication.isPlaying) tutorial.Open();
                    Field(tutorial, "feedback").SetValue(tutorial, oldFeedback);
                }
            }
            catch (Exception exception) { status = "FAIL"; error += "\nCleanup: " + exception; }
            finally
            {
                if (favoritesExisted) PlayerPrefs.SetString(BlockHelpPreferences.Key, oldFavorites);
                else PlayerPrefs.DeleteKey(BlockHelpPreferences.Key);
                foreach (var pair in tutorialPrefs)
                    if (pair.Value.HasValue) PlayerPrefs.SetInt(pair.Key, pair.Value.Value); else PlayerPrefs.DeleteKey(pair.Key);
                PlayerPrefs.Save();
                if (help != null) Read<BlockHelpPreferences>(help, "preferences").Load();
            }
        }
    }

    private static bool IsSuspendedType(Behaviour component) => component is ProgrammingCanvasPan
        or ProgrammingWorkspaceZoom or ArenaViewportNavigation or ProgrammingSplitter or SimulationDebugConsole;
    private static FieldInfo Field(object target, string name) => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new MissingFieldException(target.GetType().Name, name);
    private static T Read<T>(object target, string name) => (T)Field(target, name).GetValue(target);
    private static T ReadProperty<T>(object target, string name) => (T)target.GetType()
        .GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(target);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

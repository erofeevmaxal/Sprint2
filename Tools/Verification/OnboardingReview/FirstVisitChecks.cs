using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sprint2.Presentation.Menu;
using Sprint2.Presentation.Tutorial;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Bound UI callbacks and frame observation, not physical mouse input. No Assets fixture is installed.
public static class FirstVisitChecks
{
    private const string Session = "Sprint2.Onboarding.FirstVisitChecks";
    private const string Prefix = "Sprint2.Tutorial.";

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
        ?? throw new InvalidOperationException("Call Start in unpaused StartMenu Play Mode first.");

    private sealed class Probe
    {
        private readonly StartMenuView menu;
        private readonly Dictionary<string, int?> preferences = new();
        private readonly bool originalOpenOnLoad;
        private readonly List<string> passed = new();
        private readonly List<string> unityErrors = new();
        private TutorialController tutorial;
        private string status = "READY", error, secondTitle, secondBody;
        private bool listening, restored, finishing;
        private int mainLoads, phase, changedFrame;
        private double startedAt, finishedAt;

        internal Probe()
        {
            Require(EditorApplication.isPlaying && !EditorApplication.isPaused, "Use unpaused Play Mode.");
            Require(SceneManager.GetActiveScene().name == "StartMenu", "Start only from StartMenu, before entering Main.");
            Require(UnityEngine.Object.FindFirstObjectByType<TutorialController>() == null, "Main/tutorial is already loaded.");
            menu = UnityEngine.Object.FindFirstObjectByType<StartMenuView>();
            Require(menu != null && menu.GameplayScene == "Main" && menu.MainPanel.activeInHierarchy
                && menu.PlayButton != null && menu.PlayButton.IsInteractable() && menu.PlayButton.gameObject.activeInHierarchy,
                "The actual StartMenu Play button is not available.");
            foreach (string suffix in new[] { "Version", "Page", "Completed" })
            {
                string key = Prefix + suffix;
                preferences[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;
            }
            originalOpenOnLoad = TutorialSession.OpenOnLoad;
        }

        internal object Handle(string command)
        {
            if (command == "start" && status == "READY") Begin();
            if (command == "stop" && listening) Finish("STOPPED");
            return new
            {
                status, phase, observing = listening, restored, mainLoads, error,
                elapsedSeconds = (listening ? EditorApplication.timeSinceStartup : finishedAt) - startedAt,
                passed = passed.ToArray(), unityErrors = unityErrors.ToArray(),
                scope = "Real Play/Next/Close/Help callbacks and live scene observation; no physical mouse, drag or editor-field testing. Main remains loaded; tutorial closes during cleanup."
            };
        }

        private void Begin()
        {
            startedAt = EditorApplication.timeSinceStartup;
            status = "WAITING_FOR_MAIN";
            listening = true;
            EditorApplication.update += Observe;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;
            SceneManager.sceneLoaded += SceneLoaded;
            Application.logMessageReceived += RecordLog;
            try
            {
                int version = (int)typeof(TutorialSession).GetField("Version", BindingFlags.Static | BindingFlags.NonPublic)
                    .GetRawConstantValue();
                foreach (string key in preferences.Keys) PlayerPrefs.DeleteKey(key);
                Require(TutorialSession.IsFirstVisit, "Missing tutorial preferences are not a first visit.");
                PlayerPrefs.SetInt(Prefix + "Version", version);
                Require(!TutorialSession.IsFirstVisit, "Current version incorrectly forces first-visit onboarding again.");
                PlayerPrefs.SetInt(Prefix + "Version", version - 1);
                Require(TutorialSession.IsFirstVisit, "Older tutorial version does not request onboarding again.");
                passed.Add("Missing/current/older version detection");
                foreach (string key in preferences.Keys) PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                TutorialSession.OpenOnLoad = false; // The ordinary Play handler must request opening itself.
                menu.SoloButton.onClick.Invoke();
                menu.PlayButton.onClick.Invoke();
            }
            catch (Exception exception) { Fail(exception); }
        }

        private void Observe()
        {
            try
            {
                Require(EditorApplication.isPlaying && !EditorApplication.isPaused, "Play Mode ended or paused during the check.");
                Require(EditorApplication.timeSinceStartup - startedAt <= 30, "Timed out waiting for Main/tutorial after 30 seconds.");
                Require(unityErrors.Count == 0, "Unity logged errors during the first-visit path.");
                Require(mainLoads <= 1, "Main was loaded more than once.");
                if (SceneManager.GetActiveScene().name != "Main") return;
                if (tutorial == null) tutorial = UnityEngine.Object.FindFirstObjectByType<TutorialController>();
                if (tutorial == null || !tutorial.Editor.IsInitialized || !tutorial.IsOpen) return;

                if (phase == 0)
                {
                    Require(mainLoads == 1, "The Play callback did not produce exactly one Main load.");
                    Require(Page() == 0 && tutorial.Panel.Title.text == "Твоя цель"
                        && tutorial.Panel.Progress.text.StartsWith("Шаг 1 из ") && tutorial.Panel.gameObject.activeInHierarchy,
                        "Fresh ordinary Play did not show the first tutorial page.");
                    Require(!TutorialSession.OpenOnLoad && !TutorialSession.IsFirstVisit,
                        "The first-visit request was not consumed and saved by the live controller.");
                    passed.Add("Ordinary Play opens Main and the first tutorial page after initialization");
                    Require(tutorial.Panel.Next.IsInteractable(), "Manual Next is not available.");
                    tutorial.Panel.Next.onClick.Invoke();
                    Require(Page() == 1, "Next callback did not advance one page.");
                    secondTitle = tutorial.Panel.Title.text;
                    secondBody = tutorial.Panel.Body.text;
                    Require(secondTitle != "Твоя цель", "Next left the first page title unchanged.");
                    tutorial.Panel.Close.onClick.Invoke();
                    Require(!tutorial.IsOpen && !tutorial.Panel.gameObject.activeSelf, "Close did not hide the helper.");
                    Require(PlayerPrefs.GetInt(Prefix + "Page", -1) == 1, "Closing did not save the second page.");
                    tutorial.OpenButton.onClick.Invoke();
                    Require(tutorial.IsOpen, "Help callback did not reopen the initialized helper.");
                    changedFrame = Time.frameCount;
                    phase = 1;
                    status = "CHECKING_REOPEN";
                    return;
                }

                if (Time.frameCount <= changedFrame) return;
                Require(Page() == 1 && tutorial.Panel.gameObject.activeInHierarchy
                    && tutorial.Panel.Title.text == secondTitle && tutorial.Panel.Body.text == secondBody,
                    "Reopening or the following frame reset the saved page.");
                Require(!TutorialSession.OpenOnLoad && !TutorialSession.IsFirstVisit,
                    "Reopening created another first-visit request.");
                passed.Add("Next, Close and Help preserve the second page across a later frame");
                Finish("PASS");
            }
            catch (Exception exception) { Fail(exception); }
        }

        private int Page() => (int)typeof(TutorialController).GetField("page", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(tutorial);

        private void SceneLoaded(Scene scene, LoadSceneMode mode) { if (scene.name == "Main") mainLoads++; }
        private void PlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode) Fail(new InvalidOperationException("Play Mode stopped before completion."));
        }
        private void BeforeReload() => Fail(new InvalidOperationException("Assembly reload interrupted the observer."));
        private void RecordLog(string message, string trace, LogType type)
        {
            if (type is LogType.Error or LogType.Exception or LogType.Assert) unityErrors.Add(message);
        }
        private void Fail(Exception exception) { error = exception.ToString(); Finish("FAIL"); }

        private void Finish(string result)
        {
            if (!listening || finishing) return;
            finishing = true;
            EditorApplication.update -= Observe;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= BeforeReload;
            SceneManager.sceneLoaded -= SceneLoaded;
            try
            {
                if (tutorial == null) tutorial = UnityEngine.Object.FindFirstObjectByType<TutorialController>();
                if (tutorial != null) tutorial.Close(); // Close writes progress; restore the snapshot after it.
            }
            catch (Exception exception) { error = exception.ToString(); result = "FAIL"; }
            finally
            {
                try
                {
                    foreach (var preference in preferences)
                        if (preference.Value.HasValue) PlayerPrefs.SetInt(preference.Key, preference.Value.Value);
                        else PlayerPrefs.DeleteKey(preference.Key);
                    TutorialSession.OpenOnLoad = originalOpenOnLoad;
                    PlayerPrefs.Save();
                    restored = preferences.All(item => PlayerPrefs.HasKey(item.Key) == item.Value.HasValue
                        && (!item.Value.HasValue || PlayerPrefs.GetInt(item.Key) == item.Value.Value))
                        && TutorialSession.OpenOnLoad == originalOpenOnLoad;
                    Require(restored, "Tutorial preference snapshot was not restored exactly.");
                }
                catch (Exception exception) { error = exception.ToString(); result = "FAIL"; }
                finally
                {
                    Application.logMessageReceived -= RecordLog;
                    listening = false;
                    finishedAt = EditorApplication.timeSinceStartup;
                    status = unityErrors.Count == 0 ? result : "FAIL";
                    finishing = false;
                }
            }
        }
    }

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

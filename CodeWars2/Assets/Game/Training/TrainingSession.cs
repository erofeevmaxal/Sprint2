using System;
using System.Collections.Generic;
using Sprint2.Composition;
using Sprint2.Match;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sprint2.Training
{
    public enum TrainingStage
    {
        PlaceRobot, CreateRule, AssignRule, PaintWall, PushWall, Rescue, DefeatRobot, DestroyBase, Won
    }

    public static class TrainingSession
    {
        private const string MenuScene = "StartMenu";
        private const string ProgressKey = "Paints.Training.Course.v2";
        private static string pendingScene, pendingDraft, retryDraft;
        private static TrainingStage pendingStage;
        private static int pendingChapter, pendingExercise;
        private static bool pendingTraining, leaving, passed, openIndexOnEntry;
        private static TrainingProgress progress;
        private static string assignedTactic;
        private static Dictionary<(int chapter, int exercise), string> pausedDrafts = new();
        internal static string EarnedTactic => Progress.RetreatTactic;

        internal static void RememberRetreat(string snapshot) => assignedTactic = snapshot;

        public static bool Active { get; private set; }
        public static TrainingStage EntryStage { get; private set; }
        public static TrainingStage Stage { get; internal set; }
        public static int Chapter { get; private set; }
        public static int Exercise { get; private set; }
        public static bool Practice => Active && TrainingCourse.Get(Chapter, Exercise).Task == CourseTask.PracticeMatch;
        public static bool Guided => Active && !Practice;
        public static bool Advanced => Guided && Chapter > 0;

        private static TrainingProgress Progress
        {
            get
            {
                if (progress != null) return progress;
                var data = PlayerPrefs.GetString(ProgressKey, "");
                if (data.Length != 0)
                    try { progress = JsonUtility.FromJson<TrainingProgress>(data); }
                    catch (ArgumentException error) { Debug.LogWarning(error.Message); }
                return progress ??= new TrainingProgress();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            SceneManager.sceneLoaded -= ReturnedToMenu;
            pendingScene = pendingDraft = retryDraft = null;
            leaving = false;
            progress = null;
            Begin(false);
        }

        internal static void Begin(bool training)
        {
            pausedDrafts = new();
            (int chapter, int exercise) next = training ? Progress.ResumePoint() : (0, 0);
            Enter(training, next.chapter, next.exercise);
            if (training)
            {
                Stage = EntryStage = Progress.ResumeStage(next.chapter, next.exercise);
                openIndexOnEntry = Progress.Started;
            }
        }

        private static void Enter(bool training, int chapter, int exercise)
        {
            Active = training;
            Chapter = chapter;
            Exercise = exercise;
            retryDraft = assignedTactic = null;
            Stage = EntryStage = TrainingStage.PlaceRobot;
            passed = openIndexOnEntry = false;
        }

        internal static bool TakeLessonIndexRequest()
        {
            bool open = openIndexOnEntry;
            openIndexOnEntry = false;
            return open;
        }

        internal static bool HasFinished(CourseStep step) => Progress.HasFinished(step);

        internal static void AdvanceFirstMatch()
        {
            if (!Active || Chapter != 0 || Stage >= TrainingStage.Won || leaving) return;
            Progress.FinishStep(Stage);
            Stage++;
            if (Stage < TrainingStage.Won)
            {
                Progress.Select(CourseStep.Current);
                SaveProgress();
            }
        }

        internal static void Visit(CourseStep step, string currentDraft = null, bool restart = false)
        {
            if (!Active || leaving || !step.Valid) return;
            if (restart) pausedDrafts.Clear();
            else if (Advanced && !passed && currentDraft != null) pausedDrafts[(Chapter, Exercise)] = currentDraft;
            Progress.Select(step);
            SaveProgress();
            OpenExercise(step.Chapter, step.Exercise, stage: step.Stage);
        }

        public static void CompleteExercise()
        {
            if (!Active || leaving || passed) return;
            passed = true;
            if (!Progress.Complete(Chapter, Exercise)) return;
            if (assignedTactic != null && TrainingCourse.Get(Chapter, Exercise).Task == CourseTask.Retreat)
                Progress.RetreatTactic = assignedTactic;
            SaveProgress();
        }

        public static void NextExercise()
        {
            if (!passed || leaving || !Active) return;
            var next = TrainingCourse.Next(Chapter, Exercise);
            if (next.HasValue) OpenExercise(next.Value.chapter, next.Value.exercise);
            else ExitToMenu();
        }

        public static void Retry(string draft)
        {
            if ((!Advanced && !Practice) || leaving || passed) return;
            OpenExercise(Chapter, Exercise, draft);
        }

        internal static string TakeRetryDraft()
        {
            var draft = retryDraft;
            retryDraft = null;
            return draft;
        }

        public static void ExitToMenu() => Leave(null, false);

        private static void OpenExercise(int chapter, int exercise, string draft = null,
            TrainingStage stage = TrainingStage.PlaceRobot)
        {
            if (pausedDrafts.TryGetValue((chapter, exercise), out var saved))
            {
                draft ??= saved;
                pausedDrafts.Remove((chapter, exercise));
            }
            pendingStage = stage;
            pendingDraft = draft;
            Leave(SceneManager.GetActiveScene().name, true, chapter, exercise);
        }

        private static void SaveProgress()
        {
            if (!Application.isPlaying) return;
            PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(Progress));
            PlayerPrefs.Save();
        }

        private static void Leave(string nextScene, bool training, int chapter = 0, int exercise = 0)
        {
            if (!Active || leaving) return;
            leaving = true;
            pendingScene = nextScene;
            pendingTraining = training;
            pendingChapter = chapter;
            pendingExercise = exercise;
            SceneManager.sceneLoaded += ReturnedToMenu;
            SceneManager.LoadScene(MenuScene);
        }

        private static void ReturnedToMenu(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != MenuScene) return;
            SceneManager.sceneLoaded -= ReturnedToMenu;
            Enter(pendingTraining, pendingChapter, pendingExercise);
            if (pendingTraining) Stage = EntryStage = pendingStage;
            retryDraft = pendingDraft;
            pendingDraft = null;
            SoloSession.Accumulation = false;
            SoloSession.Sandbox = !pendingTraining;
            ProgrammingPreviewBootstrap.ResetLocalSession();
            leaving = false;
            string nextScene = pendingScene;
            pendingScene = null;
            if (nextScene != null) SceneManager.LoadScene(nextScene);
        }
    }
}

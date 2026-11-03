using System.IO;
using System.Linq;
using Sprint2.Affiliation;
using Sprint2.Match;
using Sprint2.Presentation.Robots;
using Sprint2.Programming.Execution;
using Sprint2.Robots;
using Unity.Scenes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sprint2.Editor
{
    public static class SimulationSceneSetup
    {
        public const string ScenePath = "Assets/Scenes/Simulation.unity";
        private const string Folder = "Assets/Game/Match/Prefabs/";

        [MenuItem("Sprint2/Prepare Robot Simulation")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Use Edit Mode.");
            var main = SceneManager.GetActiveScene();
            if (main.path != WindowsBuild.ScenePath)
                throw new System.InvalidOperationException("Open Main before preparing simulation.");

            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();
            var match = SavePrefab<MatchAuthoring>("MatchState");
            var body = SavePrefab<RobotBodyAuthoring>("RobotBody");
            var executor = SavePrefab<ProgramExecutorAuthoring>("ProgramExecutor");
            var arena = ArenaCollisionAssets.Create();
            var arenaScene = ArenaPreviewSetup.OpenArenaScene();
            if (arenaScene.GetRootGameObjects().All(root => root.name != arena.name))
                PrefabUtility.InstantiatePrefab(arena, arenaScene);
            EditorSceneManager.SaveScene(arenaScene);

            PrepareViews();
            UpdateShell();

            var simulation = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            PrefabUtility.InstantiatePrefab(match, simulation);
            var views = main.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<RobotEntityView>()).ToArray();
            foreach (var view in views)
            {
                var robot = (GameObject)PrefabUtility.InstantiatePrefab(body, simulation);
                robot.name = $"Robot-{view.Player}-{view.Slot}";
                robot.transform.SetPositionAndRotation(new Vector3(view.transform.position.x, view.transform.position.y, 0), view.transform.rotation);
                var authoring = robot.GetComponent<RobotBodyAuthoring>();
                authoring.Player = view.Player;
                authoring.Color = view.Player == 0 ? AffiliationColor.Blue : AffiliationColor.Red;
                authoring.Slot = view.Slot;
                PrefabUtility.RecordPrefabInstancePropertyModifications(robot.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(authoring);

                var runner = (GameObject)PrefabUtility.InstantiatePrefab(executor, simulation);
                runner.name = $"Executor-{view.Player}-{view.Slot}";
                var execution = runner.GetComponent<ProgramExecutorAuthoring>();
                execution.Robot = authoring;
                execution.Player = view.Player;
                execution.ProgramSlot = view.Slot;
                PrefabUtility.RecordPrefabInstancePropertyModifications(execution);
            }
            EditorSceneManager.SaveScene(simulation, ScenePath);
            EditorSceneManager.CloseScene(simulation, true);

            var existing = main.GetRootGameObjects().Select(root => root.GetComponent<SubScene>())
                .FirstOrDefault(value => value != null && value.SceneAsset != null
                    && AssetDatabase.GetAssetPath(value.SceneAsset) == ScenePath);
            if (existing == null)
            {
                var root = new GameObject("Simulation", typeof(SubScene));
                SceneManager.MoveGameObjectToScene(root, main);
                existing = root.GetComponent<SubScene>();
            }
            existing.SceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            existing.AutoLoadScene = true;
            EditorSceneManager.MarkSceneDirty(main);
            EditorSceneManager.SaveScene(main);
            AssetDatabase.SaveAssets();
        }

        private static GameObject SavePrefab<T>(string name) where T : Component
        {
            string path = Folder + name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) return prefab;
            var root = new GameObject(name, typeof(T));
            prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void PrepareViews()
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerBaseAssets.PrefabPath);
            try
            {
                for (int player = 0; player < 2; player++)
                {
                    var team = root.transform.Find(player == 0 ? "BlueBase" : "RedBase");
                    for (int slot = 0; slot < team.childCount; slot++)
                    {
                        var view = team.GetChild(slot).GetComponent<RobotEntityView>();
                        if (view == null) view = team.GetChild(slot).gameObject.AddComponent<RobotEntityView>();
                        view.Player = player;
                        view.Slot = slot;
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, PlayerBaseAssets.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void UpdateShell()
        {
            const string editorPath = "Assets/Game/Prefabs/ProgrammingEditor.prefab";
            var editor = PrefabUtility.LoadPrefabContents(editorPath);
            try
            {
                MatchControlsAssets.LimitRobotTabs(editor);
                PrefabUtility.SaveAsPrefabAsset(editor, editorPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(editor); }

            var root = PrefabUtility.LoadPrefabContents(ProgrammingShellAssets.PrefabPath);
            try
            {
                MatchControlsAssets.Apply(root);
                PrefabUtility.SaveAsPrefabAsset(root, ProgrammingShellAssets.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}

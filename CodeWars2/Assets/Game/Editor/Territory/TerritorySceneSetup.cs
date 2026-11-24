using System.IO;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Presentation.Arena;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sprint2.Editor
{
    public static class TerritorySceneSetup
    {
        public const string Folder = "Assets/Game/Arena/Cells/Assets/";
        public const string CellsPath = Folder + "ArenaCells.prefab";
        public const string CellPath = Folder + "Cell.prefab";

        [MenuItem("Sprint2/Prepare Territory And Round Results")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Use Edit Mode.");
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var view = TerritoryViewAssets.Prepare(out var visuals);
            TerritoryViewAssets.InstallInMain(view);

            PrepareCells(visuals);
            PrepareMatch();
            PrepareSubScene();
            RoundResultsAssets.Apply(visuals.Length);
            AssetDatabase.SaveAssets();
        }

        private static void PrepareCells(CellVisual[] cells)
        {
            var cellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CellPath);
            if (cellPrefab == null)
            {
                var cell = new GameObject("Cell", typeof(ArenaCellAuthoring));
                cellPrefab = PrefabUtility.SaveAsPrefabAsset(cell, CellPath);
                Object.DestroyImmediate(cell);
            }

            var root = new GameObject("ArenaCells");
            try
            {
                foreach (var visual in cells)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(cellPrefab, root.transform);
                    var coordinate = visual.Coordinate;
                    instance.name = $"Cell-{coordinate.x}-{coordinate.y}";
                    instance.transform.localPosition = new Vector3(coordinate.x + 0.5f, coordinate.y + 0.5f, 0);
                    var authoring = instance.GetComponent<ArenaCellAuthoring>();
                    authoring.Coordinate = coordinate;
                    authoring.InitialOwner = coordinate.x < 0 ? TerritoryOwner.Blue : TerritoryOwner.Red;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(authoring);
                }
                PrefabUtility.SaveAsPrefabAsset(root, CellsPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void PrepareMatch()
        {
            const string path = "Assets/Game/Match/Prefabs/MatchState.prefab";
            var match = PrefabUtility.LoadPrefabContents(path);
            try
            {
                EditorUtility.SetDirty(match.GetComponent<MatchAuthoring>());
                PrefabUtility.SaveAsPrefabAsset(match, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(match); }
        }

        private static void PrepareSubScene()
        {
            var scene = SceneManager.GetSceneByPath(SimulationSceneSetup.ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(SimulationSceneSetup.ScenePath, OpenSceneMode.Additive);
            else if (scene.isDirty) throw new System.InvalidOperationException("Save Simulation before preparing cells.");

            try
            {
                foreach (var root in scene.GetRootGameObjects())
                    if (root.name == "ArenaCells") Object.DestroyImmediate(root);
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CellsPath), scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}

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
        private const string ArenaPath = "Assets/Game/Arena/Assets/Arena.prefab";

        [MenuItem("Sprint2/Prepare Territory And Round Results")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Use Edit Mode.");
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var arena = PrefabUtility.LoadPrefabContents(ArenaPath);
            CellVisual[] visuals;
            try
            {
                var floor = arena.transform.Find("Floor").GetComponent<MeshFilter>().sharedMesh;
                var mesh = CellMeshBuilder.Build(floor, out visuals);
                string meshPath = Folder + "TerritoryCells.asset";
                var saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (saved == null) AssetDatabase.CreateAsset(mesh, meshPath);
                else
                {
                    EditorUtility.CopySerialized(mesh, saved);
                    Object.DestroyImmediate(mesh);
                    mesh = saved;
                }

                var previous = arena.transform.Find("Territory");
                if (previous != null) Object.DestroyImmediate(previous.gameObject);
                var view = new GameObject("Territory", typeof(MeshFilter), typeof(MeshRenderer), typeof(ArenaCellsView));
                view.transform.SetParent(arena.transform, false);
                view.GetComponent<MeshFilter>().sharedMesh = mesh;
                view.GetComponent<ArenaCellsView>().Cells = visuals;
                string materialPath = Folder + "Territory.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    material = new Material(Shader.Find("Sprites/Default"));
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                var renderer = view.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                PrefabUtility.SaveAsPrefabAsset(arena, ArenaPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(arena); }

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

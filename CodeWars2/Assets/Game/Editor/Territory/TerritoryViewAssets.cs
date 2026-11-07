using System.Linq;
using Sprint2.Presentation.Arena;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Sprint2.Editor
{
    public static class TerritoryViewAssets
    {
        public const string ViewPath = TerritorySceneSetup.Folder + "TerritoryView.prefab";
        private const string PaintedCellPath = TerritorySceneSetup.Folder + "PaintedCell.prefab";

        [MenuItem("Sprint2/Rebuild Painted Cells")]
        public static void RebuildPaintedCells()
        {
            Prepare(out _);
        }

        public static GameObject Prepare(out CellVisual[] visuals)
        {
            var arena = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Arena/Assets/Arena.prefab");
            var floor = arena.transform.Find("Floor").GetComponent<MeshFilter>().sharedMesh;
            var paintedCell = AssetDatabase.LoadAssetAtPath<GameObject>(PaintedCellPath);
            var mesh = CellMeshBuilder.Build(floor, paintedCell.GetComponent<MeshFilter>(), out visuals);
            string meshPath = TerritorySceneSetup.Folder + "TerritoryCells.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (saved == null) AssetDatabase.CreateAsset(mesh, meshPath);
            else
            {
                EditorUtility.CopySerialized(mesh, saved);
                Object.DestroyImmediate(mesh);
                mesh = saved;
                AssetDatabase.SaveAssetIfDirty(mesh);
            }

            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(ViewPath) != null;
            var root = exists
                ? PrefabUtility.LoadPrefabContents(ViewPath)
                : new GameObject("TerritoryView", typeof(MeshFilter), typeof(MeshRenderer), typeof(ArenaCellsView));

            try
            {
                root.GetComponent<MeshFilter>().sharedMesh = mesh;
                root.GetComponent<ArenaCellsView>().Cells = visuals;
                root.transform.localPosition = new Vector3(0, 0, ArenaRenderOrder.CellDepth);
                var renderer = root.GetComponent<MeshRenderer>();
                var templateRenderer = paintedCell.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = templateRenderer.sharedMaterial;
                renderer.sortingLayerName = ArenaRenderOrder.Cells;
                renderer.sortingOrder = 0;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return PrefabUtility.SaveAsPrefabAsset(root, ViewPath);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        public static void InstallInMain(GameObject prefab)
        {
            var scene = SceneManager.GetSceneByPath(WindowsBuild.ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(WindowsBuild.ScenePath, OpenSceneMode.Additive);
            else if (scene.isDirty) throw new System.InvalidOperationException("Save Main before preparing territory.");

            try
            {
                var existing = scene.GetRootGameObjects().SingleOrDefault(root => root.GetComponent<ArenaCellsView>() != null);
                if (existing == null) PrefabUtility.InstantiatePrefab(prefab, scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}

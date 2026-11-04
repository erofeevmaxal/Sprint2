using System.Linq;
using Sprint2.Presentation.Arena;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sprint2.Editor
{
    public static class TerritoryViewAssets
    {
        public const string ViewPath = TerritorySceneSetup.Folder + "TerritoryView.prefab";

        public static GameObject Prepare(out CellVisual[] visuals)
        {
            var arena = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Arena/Assets/Arena.prefab");
            var floor = arena.transform.Find("Floor").GetComponent<MeshFilter>().sharedMesh;
            var mesh = CellMeshBuilder.Build(floor, out visuals);
            string meshPath = TerritorySceneSetup.Folder + "TerritoryCells.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (saved == null) AssetDatabase.CreateAsset(mesh, meshPath);
            else
            {
                EditorUtility.CopySerialized(mesh, saved);
                Object.DestroyImmediate(mesh);
                mesh = saved;
            }

            var root = new GameObject("Territory", typeof(MeshFilter), typeof(MeshRenderer), typeof(ArenaCellsView));
            try
            {
                root.GetComponent<MeshFilter>().sharedMesh = mesh;
                root.GetComponent<ArenaCellsView>().Cells = visuals;
                string materialPath = TerritorySceneSetup.Folder + "Territory.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    material = new Material(Shader.Find("Sprites/Default"));
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                var renderer = root.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return PrefabUtility.SaveAsPrefabAsset(root, ViewPath);
            }
            finally { Object.DestroyImmediate(root); }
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

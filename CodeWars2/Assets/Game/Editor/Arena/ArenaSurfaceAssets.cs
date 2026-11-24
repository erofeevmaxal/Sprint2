using Sprint2.WorldObjects.Walls;
using UnityEditor;
using UnityEngine;

namespace Sprint2.Editor
{
    public static class ArenaSurfaceAssets
    {
        private const string Folder = "Assets/Game/Presentation/Arena/Trim";

        [MenuItem("Sprint2/Rebuild Arena Surfaces")]
        public static void Apply()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Game/Presentation/Arena", "Trim");
            SetShader("Assets/Game/Arena/Cells/Assets/Territory.mat", "Sprint2/Arena/Tiles");
            SetShader("Assets/Game/WorldObjects/Walls/Materials/NeutralWall.mat", "Sprint2/Arena/Figure");
            var trim = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Trim.mat");
            if (trim == null)
            {
                trim = new Material(Shader.Find("Sprint2/Arena/Trim"));
                AssetDatabase.CreateAsset(trim, Folder + "/Trim.mat");
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/WorldObjects" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<WallAuthoring>() != null)
                    Install(path, trim, false);
            }
            Install("Assets/Game/Arena/Assets/Arena.prefab", trim, true);
            var perimeter = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Arena/Assets/Materials/Perimeter.mat");
            perimeter.SetColor("_BaseColor", new Color32(34, 48, 69, 255));
            EditorUtility.SetDirty(perimeter);
            AssetDatabase.SaveAssets();
        }

        private static void SetShader(string path, string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            material.shader = Shader.Find(name);
            if (name == "Sprint2/Arena/Figure")
                material.SetColor("_BaseColor", new Color(0.67f, 0.70f, 0.81f));
            EditorUtility.SetDirty(material);
        }

        private static void Install(string path, Material material, bool perimeter)
        {
            using var contents = new PrefabUtility.EditPrefabContentsScope(path);
            var parent = perimeter ? contents.prefabContentsRoot.transform.Find("Perimeter") : contents.prefabContentsRoot.transform;
            var source = parent.GetComponent<MeshFilter>().sharedMesh;
            string meshPath = Folder + "/" + source.name + "-" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source)) + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            var generated = ArenaTrimMesh.Build(source, perimeter);
            if (mesh == null)
            {
                mesh = generated;
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            else
            {
                EditorUtility.CopySerialized(generated, mesh);
                Object.DestroyImmediate(generated);
                EditorUtility.SetDirty(mesh);
            }
            var child = parent.Find("SurfaceTrim");
            if (child == null)
            {
                child = new GameObject("SurfaceTrim", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                child.SetParent(parent, false);
            }
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = child.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerID = parent.GetComponent<MeshRenderer>().sortingLayerID;
            renderer.sortingOrder = parent.GetComponent<MeshRenderer>().sortingOrder + 1;
        }
    }
}

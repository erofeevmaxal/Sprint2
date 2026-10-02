using Sprint2.Players;
using Unity.NetCode;
using UnityEditor;
using UnityEngine;

namespace Sprint2.Editor
{
    internal static class BoardAssets
    {
        public const string Root = "Assets/Game";

        public static Material Material(string name, Color color)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", color);
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        public static GameObject CubePrefab(string name, Vector3 scale, Material material, bool player = false)
        {
            string path = $"{Root}/Prefabs/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.localScale = scale;
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            cube.GetComponent<MeshRenderer>().sharedMaterial = material;

            if (player)
            {
                cube.AddComponent<PlayerAuthoring>();
                var ghost = cube.AddComponent<GhostAuthoringComponent>();
                ghost.HasOwner = true;
                ghost.DefaultGhostMode = GhostMode.Interpolated;
                ghost.SupportedGhostModes = GhostModeMask.Interpolated;
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(cube, path);
            Object.DestroyImmediate(cube);
            return prefab;
        }
    }
}

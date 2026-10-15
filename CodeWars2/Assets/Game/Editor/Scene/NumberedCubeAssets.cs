using Sprint2.Units;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sprint2.Editor
{
    internal static class NumberedCubeAssets
    {
        public static void Create()
        {
            NumberGlyphAssets.Create();
            var prefabs = new GameObject[2, 3];
            for (int slot = 0; slot < 2; slot++)
            for (int i = 0; i < 3; i++)
                prefabs[slot, i] = CreatePrefab(i + 1, slot);

            const string path = "Assets/Game/Scenes/Board.unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            foreach (var root in scene.GetRootGameObjects())
            foreach (var point in root.GetComponentsInChildren<SpawnPointAuthoring>(true))
            {
                if (point.Index < 0) continue;
                point.Prefab = prefabs[point.Slot, point.Index];
                EditorUtility.SetDirty(point);
            }
            EditorSceneManager.SaveScene(scene);
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }

        private static GameObject CreatePrefab(int number, int slot)
        {
            var root = PrefabUtility.LoadPrefabContents("Assets/Game/Prefabs/ProgrammableCube.prefab");
            root.name = "ProgrammableCube" + number + (slot == 0 ? "" : "Opponent");
            var label = new GameObject("Number" + number, typeof(MeshFilter), typeof(MeshRenderer));
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(0, 0.515f, -0.06f);
            label.transform.localRotation = Quaternion.Euler(90, slot == 0 ? 0 : 180, 0);
            label.GetComponent<MeshFilter>().sharedMesh = NumberGlyphAssets.Mesh(number);
            label.GetComponent<MeshRenderer>().sharedMaterial = NumberGlyphAssets.Material;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"Assets/Game/Prefabs/{root.name}.prefab");
            PrefabUtility.UnloadPrefabContents(root);
            return prefab;
        }
    }
}


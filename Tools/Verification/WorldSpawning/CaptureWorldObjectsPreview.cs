using System.IO;
using System.Linq;
using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CaptureWorldObjectsPreview
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new System.Exception("Edit Mode only.");
        var main = SceneManager.GetActiveScene();
        var mainCamera = Camera.main;
        var pointsScene = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        bool pointsWereLoaded = pointsScene.IsValid() && pointsScene.isLoaded;
        if (!pointsWereLoaded)
            pointsScene = EditorSceneManager.OpenScene("Assets/Game/Scenes/WorldObjects.unity", OpenSceneMode.Additive);
        var preview = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var target = new RenderTexture(1427, 769, 24);
        var image = new Texture2D(1427, 769, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            var settings = pointsScene.GetRootGameObjects().Select(root => root.GetComponent<SpawnPoolAuthoring>())
                .Single(value => value != null);
            var pool = settings.Pool;
            float sizeMultiplier = settings.Config != null ? settings.Config.SizeMultiplier : 1;
            int index = 0;
            foreach (var point in pointsScene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>()))
            {
                var choices = pool.Prefabs.Where(prefab => prefab.GetComponent<WorldObjectAuthoring>().Type == point.Type).ToArray();
                // Fixed sample layout for inspecting all four imported objects, not a game run.
                var prefab = choices[point.Type == WorldObjectType.PlayerBase ? 0 : index++ % choices.Length];
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
                var rotation = prefab.GetComponent<WorldObjectAuthoring>().HasDirection
                    ? (Quaternion)SpawnOrientation.FaceCenter(point.transform.position)
                    : prefab.transform.rotation;
                instance.transform.SetPositionAndRotation(point.transform.position, rotation);
                instance.transform.localScale *= point.transform.localScale.x * sizeMultiplier;
            }

            var cameraObject = new GameObject("Static preview camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, preview);
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(mainCamera);
            camera.transform.SetPositionAndRotation(mainCamera.transform.position, mainCamera.transform.rotation);
            camera.targetTexture = target;
            camera.enabled = false;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
            image.Apply();

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/Verification/WorldSpawning/Artifacts"));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "world-objects-preview.png");
            File.WriteAllBytes(path, image.EncodeToPNG());
            return path;
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(image);
            target.Release();
            Object.DestroyImmediate(target);
            EditorSceneManager.CloseScene(preview, true);
            if (!pointsWereLoaded) EditorSceneManager.CloseScene(pointsScene, true);
            SceneManager.SetActiveScene(main);
        }
    }
}

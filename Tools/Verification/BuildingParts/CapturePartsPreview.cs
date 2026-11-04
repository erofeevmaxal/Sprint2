using System.IO;
using Sprint2.Presentation.Affiliation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class CapturePartsPreview
{
    public static string Run()
    {
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var target = new RenderTexture(1600, 960, 24);
        var image = new Texture2D(1600, 960, TextureFormat.RGBA32, false);
        var oldTarget = RenderTexture.active;
        try
        {
            var names = new[] { "Generator", "Reservoir", "Beacon", "Cannon", "PlayerBase" };
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < names.Length; col++)
            {
                var name = names[col];
                string folder = name == "PlayerBase" ? "PlayerBase/" : "StationaryPOI/" + name + "/";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/WorldObjects/" + folder + name + ".prefab");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.position = new Vector3((col - 2) * 3, (1 - row) * 3, 0);
                foreach (var child in instance.GetComponentsInChildren<Transform>()) child.gameObject.layer = 31;
                foreach (var part in instance.GetComponentsInChildren<ColorSpritesAuthoring>())
                    part.GetComponent<SpriteRenderer>().sprite = row == 0 ? part.Neutral : row == 1 ? part.Blue : part.Red;
            }
            var cameraObject = new GameObject("Parts preview camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            cameraObject.transform.position = new Vector3(0, 0, -20);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.cullingMask = 1 << 31;
            camera.orthographicSize = 4.8f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.12f, .14f, .19f, 1);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
            image.Apply();
            string folderPath = Path.GetFullPath("../Tools/Verification/BuildingParts/Artifacts");
            Directory.CreateDirectory(folderPath);
            string path = Path.Combine(folderPath, "assembled.png");
            File.WriteAllBytes(path, image.EncodeToPNG());
            return path;
        }
        finally
        {
            RenderTexture.active = oldTarget;
            Object.DestroyImmediate(image);
            target.Release();
            Object.DestroyImmediate(target);
            EditorSceneManager.CloseScene(scene, true);
            SceneManager.SetActiveScene(previous);
        }
    }
}

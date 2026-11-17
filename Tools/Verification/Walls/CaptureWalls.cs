using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CaptureWalls
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new System.Exception("Edit Mode only.");
        var source = Camera.main;
        var scene = EditorSceneManager.NewPreviewScene();
        var cameraObject = new GameObject("Wall layout preview camera");
        SceneManager.MoveGameObjectToScene(cameraObject, scene);
        var camera = cameraObject.AddComponent<Camera>();
        camera.CopyFrom(source);
        camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        camera.scene = scene;
        var worldObjects = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        foreach (var filter in worldObjects.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshFilter>()))
        {
            var renderer = filter.GetComponent<MeshRenderer>();
            if (renderer == null) continue;
            var item = new GameObject(filter.name);
            SceneManager.MoveGameObjectToScene(item, scene);
            item.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
            item.transform.localScale = filter.transform.lossyScale;
            item.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var copy = item.AddComponent<MeshRenderer>();
            copy.sharedMaterials = renderer.sharedMaterials;
            copy.sortingLayerID = renderer.sortingLayerID;
            copy.sortingOrder = renderer.sortingOrder;
        }
        var target = source.targetTexture;
        var previous = RenderTexture.active;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
            image.Apply();
            string folder = Path.GetFullPath("../Tools/Verification/Walls/Artifacts");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "walls-preview.png");
            File.WriteAllBytes(path, image.EncodeToPNG());
            return path;
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(image);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}

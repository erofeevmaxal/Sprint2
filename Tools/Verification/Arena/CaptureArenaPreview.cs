using System.IO;
using UnityEditor;
using UnityEngine;

public static class CaptureArenaPreview
{
    public static string Run()
    {
        if (EditorApplication.isPlaying)
            throw new System.Exception("Capture the scene in Edit Mode.");

        var camera = Camera.main;
        camera.Render();
        var target = camera.targetTexture;
        var previous = RenderTexture.active;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);

        try
        {
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
            image.Apply();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath,
                "../../Tools/Verification/Arena/Artifacts"));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "arena-preview.png");
            File.WriteAllBytes(path, image.EncodeToPNG());
            return path;
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(image);
        }
    }
}

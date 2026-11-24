using System;
using System.IO;
using Sprint2.Match;
using Sprint2.Presentation.Results;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class CaptureTerritoryScore
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/Verification/TerritoryScore/Artifacts"));
        Directory.CreateDirectory(folder);
        var scene = EditorSceneManager.NewPreviewScene();
        var target = new RenderTexture(660, 140, 24);
        try
        {
            var cameraObject = new GameObject("HUD preview camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.GetComponent<Camera>();
            camera.scene = scene;
            camera.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16, 21, 31, 255);
            camera.targetTexture = target;
            var canvasObject = new GameObject("Preview canvas", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvasObject, scene);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Sprint2.Editor.TerritoryScoreAssets.PrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
            var view = instance.GetComponent<TerritoryScoreView>();
            view.Display(new RoundResult { BlueCells = 600, RedCells = 260, BlueFigurePaint = 100, RedFigurePaint = 40, TotalPoints = 1000 }, 20);
            Canvas.ForceUpdateCanvases();
            camera.Render();
            Save(target, Path.Combine(folder, "score-wide.png"));

            target.Release();
            target.width = 420;
            target.Create();
            ((RectTransform)view.transform).sizeDelta = new Vector2(396, 92);
            view.Display(new RoundResult { BlueCells = 350, RedCells = 350, TotalPoints = 1000 }, 120);
            Canvas.ForceUpdateCanvases();
            camera.Render();
            Save(target, Path.Combine(folder, "score-narrow-neutral.png"));
            return "Rendered saved HUD prefab at 660px and 420px (neutral gap), without entering Play Mode: " + folder;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    private static void Save(RenderTexture target, string path)
    {
        var previous = RenderTexture.active;
        var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}

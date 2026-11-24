using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Presentation.Arena;
using Sprint2.Presentation.Results;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class CaptureTerritory
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    public static string[] Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/Verification/Territory/Artifacts"));
        Directory.CreateDirectory(folder);
        var preview = EditorSceneManager.NewPreviewScene();
        var target = new RenderTexture(1000, 800, 24);
        Mesh painted = null;
        try
        {
            var cameraObject = new GameObject("Verification camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, preview);
            var camera = cameraObject.GetComponent<Camera>();
            camera.scene = preview;
            camera.transform.position = new Vector3(0, 0, -50);
            camera.orthographic = true;
            camera.orthographicSize = 21;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.055f, 0.07f);
            camera.targetTexture = target;
            var arena = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Arena/Assets/Arena.prefab"), preview);
            var territory = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(Sprint2.Editor.TerritoryViewAssets.ViewPath), preview);
            var view = territory.GetComponent<ArenaCellsView>();
            painted = UnityEngine.Object.Instantiate(view.GetComponent<MeshFilter>().sharedMesh);
            view.GetComponent<MeshFilter>().sharedMesh = painted;
            var colors = new Color32[painted.vertexCount];
            foreach (var cell in view.Cells)
            {
                Color32 color = TerritoryPalette.Color(cell.Coordinate.x < -2 ? TerritoryOwner.Blue
                    : cell.Coordinate.x > 2 ? TerritoryOwner.Red : TerritoryOwner.Neutral);
                for (int i = cell.FirstVertex; i < cell.FirstVertex + cell.VertexCount; i++) colors[i] = color;
            }
            painted.colors32 = colors;
            camera.Render();
            Save(target, Path.Combine(folder, "painted-field.png"));
            arena.SetActive(false);
            territory.SetActive(false);

            var results = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Presentation/Results/Prefabs/RoundResults.prefab"), preview);
            var canvas = results.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            var resultView = results.GetComponent<RoundResultsView>();
            resultView.Panel.SetActive(true);
            var snapshot = Enumerable.Range(0, 900).Select(i => new ScoredCell
            {
                Coordinate = new int2(i % 40 - 20, i / 40 - 12),
                Owner = i % 3 == 0 ? TerritoryOwner.Red : TerritoryOwner.Blue
            }).ToArray();
            typeof(RoundResultsView).GetField("snapshot", Private).SetValue(resultView, snapshot);
            var score = new RoundResult { Counted = true, BlueCells = 600, RedCells = 300 };
            Canvas.ForceUpdateCanvases();
            typeof(RoundResultsView).GetMethod("Show", Private).Invoke(resultView, new object[] { score });
            if (resultView.BlueCount.text != "600" || resultView.RedCount.text != "300")
                throw new Exception("Final counts were not shown immediately.");
            Canvas.ForceUpdateCanvases();
            camera.Render();
            Save(target, Path.Combine(folder, "result-piles.png"));
            target.Release();
            target.width = 600;
            target.height = 900;
            target.Create();
            camera.Render();
            resultView.Panel.SetActive(false);
            resultView.Panel.SetActive(true);
            Canvas.ForceUpdateCanvases();
            typeof(RoundResultsView).GetMethod("LayoutTiles", Private).Invoke(resultView, new object[] { score });
            Canvas.ForceUpdateCanvases();
            resultView.Panel.GetComponent<RectMask2D>().PerformClipping();
            camera.Render();
            Save(target, Path.Combine(folder, "result-piles-narrow.png"));
            return new[] { "Rendered synthetic field and 600:300 result in a temporary preview scene; immediate counts verified. No game launched.", folder };
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
            if (painted != null) UnityEngine.Object.DestroyImmediate(painted);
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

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

public static class ArenaSurfaces
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    public static string Apply() { Sprint2.Editor.ArenaSurfaceAssets.Apply(); return "Saved arena surfaces"; }
    public static string[] Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/Verification/ArenaSurfaces/Artifacts"));
        Directory.CreateDirectory(folder);
        var preview = EditorSceneManager.NewPreviewScene();
        var target = new RenderTexture(1000, 680, 24);
        Mesh painted = null;
        try
        {
            var cameraObject = new GameObject("Verification camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, preview);
            var camera = cameraObject.GetComponent<Camera>();
            camera.scene = preview;
            camera.transform.position = new Vector3(0, 0, -50);
            camera.orthographic = true;
            camera.orthographicSize = 17;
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
                Color32 color = TerritoryPalette.Color(cell.Coordinate.x < 0 ? TerritoryOwner.Blue
                    : TerritoryOwner.Red);
                for (int i = cell.FirstVertex; i < cell.FirstVertex + cell.VertexCount; i++) colors[i] = color;
            }
            painted.colors32 = colors;
            camera.Render();
            Save(target, Path.Combine(folder, "arena.png"));
            return new[] { folder };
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


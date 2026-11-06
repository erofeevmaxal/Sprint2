using System;
using System.IO;
using System.Linq;
using Sprint2.Affiliation;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Presentation.Affiliation;
using Sprint2.Presentation.Arena;
using Sprint2.WorldObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class CapturePainterPreview
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        string folder = Path.GetFullPath("../Tools/Verification/MovablePainter/Artifacts");
        Directory.CreateDirectory(folder);
        var source = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        bool loaded = source.IsValid() && source.isLoaded;
        if (!loaded) source = EditorSceneManager.OpenScene("Assets/Game/Scenes/WorldObjects.unity", OpenSceneMode.Additive);
        var scene = EditorSceneManager.NewPreviewScene();
        Mesh territoryMesh = null;
        try
        {
            var cameraObject = new GameObject("Static verification camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.GetComponent<Camera>();
            camera.scene = scene;
            camera.transform.position = new Vector3(0, 0, -50);
            camera.orthographic = true;
            camera.orthographicSize = 16;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.055f, 0.07f);
            var arena = Object.Instantiate(source.GetRootGameObjects().Single(root => root.name == "Arena"));
            SceneManager.MoveGameObjectToScene(arena, scene);
            var points = source.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>()).ToArray();
            var settings = source.GetRootGameObjects().Select(root => root.GetComponent<SpawnPoolAuthoring>()).Single(item => item != null);
            int stationary = 0;
            foreach (var point in points)
            {
                var pool = point.Pool != null ? point.Pool : settings.Pool;
                var choices = pool.Prefabs.Where(prefab => prefab.GetComponent<WorldObjectAuthoring>().Type == point.Type).ToArray();
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(choices[point.Type == WorldObjectType.StationaryPoi ? stationary++ % choices.Length : 0], scene);
                instance.transform.position = point.transform.position;
                instance.transform.localScale *= settings.Config.SizeMultiplier;
                foreach (var sprites in instance.GetComponentsInChildren<ColorSpritesAuthoring>())
                    sprites.GetComponent<SpriteRenderer>().sprite = point.Color == AffiliationColor.Blue ? sprites.Blue : point.Color == AffiliationColor.Red ? sprites.Red : sprites.Neutral;
                if (point.Type == WorldObjectType.MovablePoi)
                {
                    var renderer = instance.GetComponent<MeshRenderer>();
                    var block = new MaterialPropertyBlock();
                    bool atBase = point.ObjectId % 100 == 1;
                    block.SetColor("_BaseColor", atBase ? (point.ObjectId < 200 ? new Color(0.45f, 0.53f, 0.9f) : new Color(0.83f, 0.37f, 0.41f)) : Color.gray);
                    renderer.SetPropertyBlock(block);
                }
            }

            var territory = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Arena/Cells/Assets/TerritoryView.prefab"), scene);
            territoryMesh = Object.Instantiate(territory.GetComponent<MeshFilter>().sharedMesh);
            territory.GetComponent<MeshFilter>().sharedMesh = territoryMesh;
            var colors = new Color32[territoryMesh.vertexCount];
            foreach (var visual in territory.GetComponent<ArenaCellsView>().Cells)
            {
                Color32 color = Color.clear;
                foreach (var home in points.Where(point => point.Type == WorldObjectType.PlayerBase))
                {
                    var zone = home.GetComponent<BuildingZoneAuthoring>();
                    var minimum = ZoneBounds.Minimum(new Unity.Mathematics.float2(home.transform.position.x, home.transform.position.y), zone.Config.SideCells);
                    if (ZoneBounds.Contains(minimum, zone.Config.SideCells, new Unity.Mathematics.int2(visual.Coordinate.x, visual.Coordinate.y)))
                        color = TerritoryPalette.Color(home.Color == AffiliationColor.Blue ? Sprint2.Arena.Cells.TerritoryOwner.Blue : Sprint2.Arena.Cells.TerritoryOwner.Red);
                }
                for (int vertex = visual.FirstVertex; vertex < visual.FirstVertex + visual.VertexCount; vertex++) colors[vertex] = color;
            }
            territoryMesh.colors32 = colors;
            var main = SceneManager.GetSceneByPath("Assets/Game/Scenes/Main.unity");
            foreach (var bar in main.GetRootGameObjects().Where(root => root.GetComponent<Sprint2.Presentation.Paint.PaintBarView>() != null))
            {
                var copy = Object.Instantiate(bar);
                SceneManager.MoveGameObjectToScene(copy, scene);
            }
            foreach (var robot in main.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Sprint2.Presentation.Robots.RobotEntityView>()))
            {
                var copy = Object.Instantiate(robot.gameObject);
                SceneManager.MoveGameObjectToScene(copy, scene);
            }
            Save(camera, 1700, 1000, Path.Combine(folder, "arena-painter-preview.png"));
            camera.transform.position = new Vector3(-20, 0, -50);
            camera.orthographicSize = 6.5f;
            Save(camera, 1000, 900, Path.Combine(folder, "base-painter-preview.png"));
            return folder;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
            if (!loaded) EditorSceneManager.CloseScene(source, true);
            if (territoryMesh != null) Object.DestroyImmediate(territoryMesh);
        }
    }

    private static void Save(Camera camera, int width, int height, string path)
    {
        var target = new RenderTexture(width, height, 24);
        var previous = RenderTexture.active;
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(target);
        }
    }
}

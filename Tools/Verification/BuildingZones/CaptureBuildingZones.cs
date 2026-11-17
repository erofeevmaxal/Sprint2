using System;
using System.IO;
using System.Linq;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.WorldObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CaptureBuildingZones
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode only.");
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/Verification/BuildingZones/Artifacts"));
        Directory.CreateDirectory(folder);
        var source = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        bool loaded = source.IsValid() && source.isLoaded;
        if (!loaded) source = EditorSceneManager.OpenScene("Assets/Game/Scenes/WorldObjects.unity", OpenSceneMode.Additive);
        var scene = EditorSceneManager.NewPreviewScene();
        var target = new RenderTexture(1400, 1000, 24);
        var previous = RenderTexture.active;
        Texture2D texture = null;
        try
        {
            var cameraObject = new GameObject("Verification camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.GetComponent<Camera>();
            camera.scene = scene;
            camera.transform.position = new Vector3(0, 0, -50);
            camera.orthographic = true;
            camera.orthographicSize = 19;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.055f, 0.07f);
            camera.targetTexture = target;

            var arena = UnityEngine.Object.Instantiate(source.GetRootGameObjects().Single(root => root.name == "Arena"));
            SceneManager.MoveGameObjectToScene(arena, scene);
            var points = source.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpawnPointAuthoring>())
                .Where(point => point.Type == WorldObjectType.Building && point.Building != Sprint2.WorldObjects.BuildingKind.Base).ToArray();
            var names = new[] { "Beacon", "Cannon", "Generator", "Reservoir", "Beacon" };
            for (int i = 0; i < points.Length; i++)
            {
                var point = UnityEngine.Object.Instantiate(points[i].gameObject);
                SceneManager.MoveGameObjectToScene(point, scene);
                point.GetComponent<BuildingZoneAuthoring>().SendMessage("Update");
                string path = "Assets/Game/WorldObjects/StationaryPOI/" + names[i] + "/" + names[i] + ".prefab";
                var building = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), scene);
                building.transform.position = points[i].transform.position;
                building.transform.localScale *= 1.8f;
            }

            camera.Render();
            RenderTexture.active = target;
            texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            string output = Path.Combine(folder, "building-zones.png");
            File.WriteAllBytes(output, texture.EncodeToPNG());
            return output;
        }
        finally
        {
            RenderTexture.active = previous;
            foreach (var camera in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>()))
                camera.targetTexture = null;
            EditorSceneManager.ClosePreviewScene(scene);
            if (!loaded) EditorSceneManager.CloseScene(source, true);
            if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(target);
        }
    }
}

using System;
using System.Linq;
using Sprint2.Arena.Spawning;
using Sprint2.WorldObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class FinishPainterAssets
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        const string folder = "Assets/Game/WorldObjects/MovablePOI/Painter/";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(folder + "Circle.asset");
        var vertices = mesh.vertices;
        for (int i = 0; i < vertices.Length; i++) vertices[i].z = -0.3f;
        mesh.vertices = vertices;
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        var outlineMaterial = AssetDatabase.LoadAssetAtPath<Material>(folder + "Outline.mat");
        if (outlineMaterial == null)
        {
            outlineMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "PainterOutline" };
            outlineMaterial.SetColor("_BaseColor", new Color(0.07f, 0.09f, 0.12f));
            AssetDatabase.CreateAsset(outlineMaterial, folder + "Outline.mat");
        }
        var root = PrefabUtility.LoadPrefabContents(folder + "Painter.prefab");
        try
        {
            var outline = root.transform.Find("Outline");
            if (outline == null)
            {
                outline = new GameObject("Outline", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                outline.SetParent(root.transform, false);
            }
            outline.localScale = Vector3.one * 1.1f;
            outline.localPosition = new Vector3(0, 0, 0.035f);
            outline.GetComponent<MeshFilter>().sharedMesh = mesh;
            outline.GetComponent<MeshRenderer>().sharedMaterial = outlineMaterial;
            outline.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            PrefabUtility.SaveAsPrefabAsset(root, folder + "Painter.prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        const string path = "Assets/Game/Scenes/WorldObjects.unity";
        var scene = SceneManager.GetSceneByPath(path);
        bool loaded = scene.IsValid() && scene.isLoaded;
        if (!loaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        foreach (var point in scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<SpawnPointAuthoring>()))
        {
            if (point.Type != WorldObjectType.MovablePoi || point.ObjectId % 100 == 1) continue;
            float side = Mathf.Sign(point.transform.position.x);
            point.transform.position = new Vector3(side * 18.5f, point.ObjectId % 100 == 2 ? 6 : -6, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(point.transform);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!loaded) EditorSceneManager.CloseScene(scene, true);
        AssetDatabase.SaveAssets();
        return "Painter renders above territory with an outline; exterior spawn points are placed in the free bays outside base zones.";
    }
}

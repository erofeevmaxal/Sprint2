using System;
using System.IO;
using System.Linq;
using Sprint2.Presentation.Paint;
using Sprint2.Presentation.Simulation;
using Sprint2.Programming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PreparePainterPresentation
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        const string folder = "Assets/Game/Presentation/Paint/Assets/";
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "PaintBar.mat");
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "PaintBar" };
            material.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(material, folder + "PaintBar.mat");
        }
        var root = new GameObject("PaintBar", typeof(PaintBarView));
        Quad(root.transform, "Background", new Vector3(0, 0, 0), new Vector3(3, 0.22f, 1), new Color(0.06f, 0.08f, 0.12f), material);
        var pivot = new GameObject("FillPivot").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(-1.45f, 0, -0.01f);
        Quad(pivot, "Fill", new Vector3(1.45f, 0, 0), new Vector3(2.9f, 0.13f, 1), new Color(0.3f, 0.8f, 1), material);
        var text = new GameObject("Amount", typeof(TextMesh)).GetComponent<TextMesh>();
        text.transform.SetParent(root.transform, false);
        text.transform.localPosition = new Vector3(0, -0.28f, -0.02f);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
        text.fontSize = 48;
        text.characterSize = 0.07f;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = Color.white;
        text.text = "100 / 100";
        var bar = root.GetComponent<PaintBarView>();
        bar.Fill = pivot;
        bar.Label = text;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "PaintBar.prefab");
        Object.DestroyImmediate(root);
        var main = SceneManager.GetSceneByPath("Assets/Game/Scenes/Main.unity");
        if (!main.IsValid() || !main.isLoaded) main = EditorSceneManager.OpenScene("Assets/Game/Scenes/Main.unity", OpenSceneMode.Additive);
        File.Copy(main.path, "../Tools/Verification/MovablePainter/Artifacts/Main.before.unity", true);
        var arenaScene = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        bool loaded = arenaScene.IsValid() && arenaScene.isLoaded;
        if (!loaded) arenaScene = EditorSceneManager.OpenScene("Assets/Game/Scenes/WorldObjects.unity", OpenSceneMode.Additive);
        var homes = arenaScene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<Sprint2.Arena.Spawning.SpawnPointAuthoring>())
            .Where(item => item.Type == Sprint2.WorldObjects.WorldObjectType.PlayerBase).ToArray();
        foreach (var home in homes)
        {
            string name = home.name + "PaintBar";
            var instance = main.GetRootGameObjects().FirstOrDefault(item => item.name == name)
                ?? (GameObject)PrefabUtility.InstantiatePrefab(prefab, main);
            instance.name = name;
            instance.transform.position = home.transform.position + new Vector3(0, -2.7f, -0.5f);
            instance.GetComponent<PaintBarView>().ObjectId = home.ObjectId;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.GetComponent<PaintBarView>());
        }
        if (!loaded) EditorSceneManager.CloseScene(arenaScene, true);
        var editor = main.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<NativeProgrammingEditor>(true)).Single();
        var viewport = main.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<ArenaViewportNavigation>(true)).Single();
        var picker = viewport.GetComponent<MapObjectPicker>() ?? viewport.gameObject.AddComponent<MapObjectPicker>();
        picker.Editor = editor;
        picker.ArenaCamera = main.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<Camera>(true)).Single(item => item.CompareTag("MainCamera"));
        EditorUtility.SetDirty(picker);
        EditorSceneManager.MarkSceneDirty(main);
        EditorSceneManager.SaveScene(main);
        AssetDatabase.SaveAssets();
        return "Saved paint-bar prefab, two base bars and map-object picker on the arena viewport.";
    }

    private static void Quad(Transform parent, string name, Vector3 position, Vector3 scale, Color color, Material material)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.name = name;
        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = position;
        quad.transform.localScale = scale;
        var renderer = quad.GetComponent<MeshRenderer>();
        var copy = new Material(material) { name = name + "PaintBar" };
        copy.SetColor("_BaseColor", color);
        string path = "Assets/Game/Presentation/Paint/Assets/" + copy.name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing == null) AssetDatabase.CreateAsset(copy, path);
        else { EditorUtility.CopySerialized(copy, existing); Object.DestroyImmediate(copy); copy = existing; }
        renderer.sharedMaterial = copy;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}

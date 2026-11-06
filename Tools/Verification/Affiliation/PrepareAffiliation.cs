using System;
using System.Linq;
using Sprint2.Affiliation;
using Sprint2.Arena.Spawning;
using Sprint2.Presentation.Affiliation;
using Sprint2.Presentation.Robots;
using Sprint2.Robots;
using Sprint2.WorldObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PrepareAffiliation
{
    private const string PoiRoot = "Assets/Game/WorldObjects/StationaryPOI/";

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        AssetDatabase.Refresh();
        foreach (string path in new[]
        {
            PoiRoot + "Cannon/Neutral.png", PoiRoot + "Cannon/Red.png",
            "Assets/Game/Robots/Art/Neutral/Idle.png"
        }) ImportSprite(path);
        ImportBlink();

        foreach (string name in new[] { "Beacon", "Generator", "Reservoir", "Cannon" })
            UpdatePoi(name);
        UpdateBase();
        foreach (string color in new[] { "Blue", "Red" }) UpdateRobotView(color);

        // Rewrite the renamed authoring field in the two point prefabs.
        foreach (string name in new[] { "BaseSpawnPoint", "StationaryPoiSpawnPoint" })
        {
            string path = "Assets/Game/Arena/Spawning/Prefabs/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try { PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { Object.DestroyImmediate(root); }
        }

        var simulation = SceneManager.GetSceneByPath("Assets/Game/Scenes/Simulation.unity");
        bool wasLoaded = simulation.IsValid() && simulation.isLoaded;
        if (!wasLoaded) simulation = EditorSceneManager.OpenScene("Assets/Game/Scenes/Simulation.unity", OpenSceneMode.Additive);
        try
        {
            foreach (var body in simulation.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<RobotBodyAuthoring>()))
            {
                body.Color = body.Player == 0 ? AffiliationColor.Blue : AffiliationColor.Red;
                PrefabUtility.RecordPrefabInstancePropertyModifications(body);
            }
            EditorSceneManager.SaveScene(simulation);
        }
        finally { if (!wasLoaded) EditorSceneManager.CloseScene(simulation, true); }

        var arena = SceneManager.GetSceneByPath("Assets/Game/Scenes/WorldObjects.unity");
        bool arenaWasLoaded = arena.IsValid() && arena.isLoaded;
        if (!arenaWasLoaded) arena = EditorSceneManager.OpenScene("Assets/Game/Scenes/WorldObjects.unity", OpenSceneMode.Additive);
        try
        {
            foreach (var root in arena.GetRootGameObjects())
            {
                var point = root.GetComponent<SpawnPointAuthoring>();
                if (point == null) continue;
                var modifications = PrefabUtility.GetPropertyModifications(root);
                foreach (var modification in modifications.Where(value => value.propertyPath == "Owner"))
                {
                    point.Color = (AffiliationColor)int.Parse(modification.value);
                    modification.propertyPath = "Color";
                }
                PrefabUtility.SetPropertyModifications(root, modifications);
                PrefabUtility.RecordPrefabInstancePropertyModifications(point);
            }
            EditorSceneManager.SaveScene(arena);
        }
        finally { if (!arenaWasLoaded) EditorSceneManager.CloseScene(arena, true); }

        AssetDatabase.SaveAssets();
        SceneView.RepaintAll();
        return "Saved shared color affiliation: four POI sprite palettes, colored base material, neutral/blue/red robot idle + blink palettes, two blue and two red robot bodies. Spawn point colors migrated from Owner without changing player/slot identities. No game was started.";
    }

    private static void ImportSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 128;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static void ImportBlink()
    {
        const string path = "Assets/Game/Robots/Art/Neutral/blink.png";
        if (AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count() == 12) return;
        ImportSprite(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.maxTextureSize = 2048;
#pragma warning disable CS0618
        // The project does not install the optional 2D Sprite Editor package.
        importer.spritesheet = Enumerable.Range(0, 12).Select(i => new SpriteMetaData
        {
            name = "blink_" + i.ToString("000"),
            rect = new Rect(i % 8 * 256, 256 - i / 8 * 256, 256, 256),
            alignment = (int)SpriteAlignment.Center,
            pivot = new Vector2(0.5f, 0.5f)
        }).ToArray();
#pragma warning restore CS0618
        importer.SaveAndReimport();
    }

    private static void UpdatePoi(string name)
    {
        string folder = PoiRoot + name + "/";
        string path = folder + name + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var sprites = root.GetComponent<ColorSpritesAuthoring>();
            if (sprites == null) sprites = root.AddComponent<ColorSpritesAuthoring>();
            sprites.Neutral = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "Neutral.png");
            sprites.Blue = AssetDatabase.LoadAssetAtPath<Sprite>(folder + (name == "Cannon" ? "Cannon.png" : "Blue.png"));
            sprites.Red = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "Red.png");
            var color = root.GetComponent<WorldObjectAuthoring>().Color;
            root.GetComponent<SpriteRenderer>().sprite = color == AffiliationColor.Blue ? sprites.Blue
                : color == AffiliationColor.Red ? sprites.Red : sprites.Neutral;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void UpdateBase()
    {
        const string path = "Assets/Game/WorldObjects/PlayerBase/PlayerBase.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (root.GetComponent<ColorMaterialAuthoring>() == null) root.AddComponent<ColorMaterialAuthoring>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void UpdateRobotView(string color)
    {
        string path = "Assets/Game/Robots/Prefabs/" + color + "Robot.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var view = root.GetComponent<RobotIdleView>();
            view.Blue = LoadRobotPalette("Blue");
            view.Red = LoadRobotPalette("Red");
            view.Neutral = LoadRobotPalette("Neutral");
            view.InitialColor = color == "Blue" ? AffiliationColor.Blue : AffiliationColor.Red;
            view.SetColor(view.InitialColor);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static RobotSpritePalette LoadRobotPalette(string color)
    {
        string folder = "Assets/Game/Robots/Art/" + color + "/";
        return new RobotSpritePalette
        {
            Idle = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "Idle.png"),
            Blink = AssetDatabase.LoadAllAssetsAtPath(folder + "blink.png").OfType<Sprite>()
                .OrderBy(sprite => sprite.name).ToArray()
        };
    }
}

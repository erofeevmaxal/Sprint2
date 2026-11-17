using System;
using System.IO;
using System.Linq;
using Sprint2.Arena.Spawning;
using Sprint2.Equipment;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Capture;
using Sprint2.WorldObjects.Discs;
using Sprint2.WorldObjects.LaserCannon;
using Sprint2.WorldObjects.Mortar;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Walls;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class PreparePassiveBuildings
{
    const string Equipment = "Assets/Game/Equipment/Prefabs/";
    const string Poi = "Assets/Game/WorldObjects/StationaryPOI/";
    const string Pools = "Assets/Game/Arena/Spawning/Pools/";
    static readonly string[] Names =
    {
        "ExtraBullet", "ParallelLayer", "SideSpray", "Ricochet",
        "WallPainting", "PaintStorage", "PaintEfficiency", "RemotePaint"
    };

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        PreparePickups();
        PrepareBeam();
        PrepareShell();
        PrepareDisc();
        ConfigureBuildings();
        ConfigurePools();
        AssetDatabase.SaveAssets();
        return "Saved eight upgrade prefabs and atlas slices, laser beam, mortar shell, ordinary disc figure, five active buildings and inert Beacon. Removed old pickup prefabs. No Play Mode.";
    }

    static void PreparePickups()
    {
        const string image = "Assets/Art/Upgrades.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(image);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(image);
        float width = texture.width / 4f;
        float height = texture.height / 2f;
        importer.spritePixelsPerUnit = width;
        var slices = new SpriteMetaData[8];
        for (int i = 0; i < 8; i++)
            slices[i] = new SpriteMetaData
            {
                name = Names[i], alignment = 0, pivot = new Vector2(0.5f, 0.5f),
                rect = new Rect(Mathf.Round(i % 4 * width), Mathf.Round((1 - i / 4) * height),
                    Mathf.Floor(width), Mathf.Floor(height))
            };
#pragma warning disable 618
        importer.spritesheet = slices;
#pragma warning restore 618
        importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(image).OfType<Sprite>().ToDictionary(sprite => sprite.name);

        foreach (string name in Names)
        {
            string path = Equipment + name + ".prefab";
            if (!File.Exists(path))
            {
                if (!AssetDatabase.CopyAsset(Equipment + "BuilderModule.prefab", path))
                    throw new Exception("Cannot copy pickup template.");
            }
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.name = name;
                root.transform.localScale = Vector3.one;
                root.transform.localRotation = Quaternion.identity;
                var pickup = root.GetComponent<ModulePickupAuthoring>();
                pickup.Kind = (ModuleKind)Enum.Parse(typeof(ModuleKind), name);
                pickup.Radius = 1.1f;
                var sprite = root.GetComponent<SpriteRenderer>();
                sprite.sprite = sprites[name];
                sprite.drawMode = SpriteDrawMode.Sliced;
                sprite.size = sprites[name].bounds.size;
                sprite.color = Color.white;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }

    static void PrepareBeam()
    {
        string path = Poi + "LaserCannon/LaserBeam.prefab";
        CopyBullet(path);
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.name = "LaserBeam";
            root.transform.localScale = Vector3.one;
            Object.DestroyImmediate(root.GetComponent<RobotBulletAuthoring>());
            root.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (root.GetComponent<LaserBeamAuthoring>() == null) root.AddComponent<LaserBeamAuthoring>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void PrepareShell()
    {
        string path = Poi + "Mortar/MortarShell.prefab";
        CopyBullet(path);
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.name = "MortarShell";
            Object.DestroyImmediate(root.GetComponent<RobotBulletAuthoring>());
            if (root.GetComponent<MortarShellAuthoring>() == null) root.AddComponent<MortarShellAuthoring>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void PrepareDisc()
    {
        string folder = Poi + "DiscLauncher";
        string capturePath = folder + "/CaptureConfig.asset";
        if (!File.Exists(capturePath) && !AssetDatabase.CopyAsset(Poi + "Beacon/CaptureConfig.asset", capturePath))
            throw new Exception("Cannot copy capture config.");
        string path = folder + "/DiscFigure.prefab";
        if (!File.Exists(path)) AssetDatabase.CopyAsset("Assets/Game/WorldObjects/Walls/Prefabs/CircleWall.prefab", path);
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.name = "DiscFigure";
            root.transform.localScale = Vector3.one * 0.5f;
            root.GetComponent<WallAuthoring>().ObjectId = 0;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        path = folder + "/DiscLauncher.prefab";
        // Placeholder appearance reuses the saved mortar sprite parts and their colour palettes.
        if (!File.Exists(path)) AssetDatabase.CopyAsset(Poi + "Mortar/Mortar.prefab", path);
        root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.name = "DiscLauncher";
            root.GetComponent<WorldObjectAuthoring>().Building = BuildingKind.DiscLauncher;
            root.GetComponent<WorldObjectAuthoring>().HasDirection = true;
            root.GetComponent<BuildingCaptureAuthoring>().Config = AssetDatabase.LoadAssetAtPath<BuildingCaptureConfig>(capturePath);
            var mortar = root.GetComponent<MortarAuthoring>();
            if (mortar != null) Object.DestroyImmediate(mortar);
            var gun = root.GetComponent<DiscLauncherAuthoring>() ?? root.AddComponent<DiscLauncherAuthoring>();
            gun.FigurePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/DiscFigure.prefab");
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void ConfigureBuildings()
    {
        string path = Poi + "LaserCannon/LaserCannon.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var gun = root.GetComponent<LaserAuthoring>() ?? root.AddComponent<LaserAuthoring>();
            gun.BeamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Poi + "LaserCannon/LaserBeam.prefab");
            root.GetComponent<WorldObjectAuthoring>().HasDirection = true;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        path = Poi + "Mortar/Mortar.prefab";
        root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var gun = root.GetComponent<MortarAuthoring>() ?? root.AddComponent<MortarAuthoring>();
            gun.ShellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Poi + "Mortar/MortarShell.prefab");
            root.GetComponent<WorldObjectAuthoring>().HasDirection = true;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        string configPath = Poi + "Generator/PaintSourceConfig.asset";
        var config = AssetDatabase.LoadAssetAtPath<PaintSourceConfig>(configPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<PaintSourceConfig>();
            AssetDatabase.CreateAsset(config, configPath);
        }
        var baseConfig = AssetDatabase.LoadAssetAtPath<PaintSourceConfig>("Assets/Game/WorldObjects/PlayerBase/PaintSourceConfig.asset");
        config.Capacity = baseConfig.Capacity;
        config.InitialPaint = baseConfig.InitialPaint;
        config.RefillPerSecond = baseConfig.RefillPerSecond * 0.3f;
        EditorUtility.SetDirty(config);
        path = Poi + "Generator/Generator.prefab";
        root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var source = root.GetComponent<PaintSourceAuthoring>() ?? root.AddComponent<PaintSourceAuthoring>();
            source.Config = config;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void ConfigurePools()
    {
        var pickups = Names.Select(name => AssetDatabase.LoadAssetAtPath<GameObject>(Equipment + name + ".prefab")).ToArray();
        var buildings = new[] { "Cannon", "LaserCannon", "DiscLauncher", "Generator", "Mortar", "Beacon" }
            .Select(name => AssetDatabase.LoadAssetAtPath<GameObject>(Poi + name + "/" + name + ".prefab")).ToArray();
        SetPool("ModulePool", pickups);
        SetPool("StationaryPoiPool", buildings);
        SetPool("DefaultSpawnPool", new[]
            { AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/WorldObjects/PlayerBase/PlayerBase.prefab") }
            .Concat(buildings).Concat(pickups).ToArray());

        foreach (string name in new[] { "Builder", "Pusher", "Painter", "Dash" })
            AssetDatabase.DeleteAsset(Equipment + name + "Module.prefab");
    }

    static void SetPool(string name, GameObject[] prefabs)
    {
        if (prefabs.Any(prefab => prefab == null)) throw new Exception("Missing prefab in " + name);
        var pool = AssetDatabase.LoadAssetAtPath<SpawnPrefabPool>(Pools + name + ".asset");
        pool.Prefabs = prefabs;
        EditorUtility.SetDirty(pool);
    }

    static void CopyBullet(string destination)
    {
        if (!File.Exists(destination)) AssetDatabase.CopyAsset("Assets/Game/Robots/Shooting/Prefabs/RobotBullet.prefab", destination);
    }
}

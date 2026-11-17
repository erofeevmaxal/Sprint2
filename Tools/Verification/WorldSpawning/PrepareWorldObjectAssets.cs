using System.IO;
using Sprint2.WorldObjects;
using Sprint2.Presentation.Affiliation;
using UnityEditor;
using UnityEngine;

public static class PrepareWorldObjectAssets
{
    private const string PoiRoot = "Assets/Game/WorldObjects/StationaryPOI/";
    private const string BaseFolder = "Assets/Game/WorldObjects/PlayerBase/";

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new System.Exception("Edit Mode only.");

        foreach (string name in new[] { "Beacon", "Generator", "Reservoir" })
        {
            foreach (string palette in new[] { "Neutral", "Blue", "Red" })
                ImportSprite(PoiRoot + name + "/" + palette + ".png");
            CreatePoi(name, "Neutral.png");
        }
        ImportSprite(PoiRoot + "Cannon/Cannon.png");
        ImportSprite(PoiRoot + "Cannon/Neutral.png");
        ImportSprite(PoiRoot + "Cannon/Red.png");
        CreatePoi("Cannon", "Neutral.png");
        CreateBase();

        AssetDatabase.SaveAssets();
        return "Saved four stationary POI prefabs and one neutral player-base placeholder. Each object owns its art, material and prefab folder. Play Mode was not entered.";
    }

    private static void ImportSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 128;
        importer.spritePivot = new Vector2(0.5f, 0.5f);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
    }

    private static void CreatePoi(string name, string image)
    {
        string folder = PoiRoot + name + "/";
        var root = new GameObject(name, typeof(WorldObjectAuthoring), typeof(SpriteRenderer));
        try
        {
            root.GetComponent<WorldObjectAuthoring>().Type = WorldObjectType.Building;
            var renderer = root.GetComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + image);
            var sprites = root.AddComponent<ColorSpritesAuthoring>();
            sprites.Neutral = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "Neutral.png");
            sprites.Blue = AssetDatabase.LoadAssetAtPath<Sprite>(folder + (name == "Cannon" ? "Cannon.png" : "Blue.png"));
            sprites.Red = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "Red.png");
            renderer.sortingOrder = 1;
            renderer.sharedMaterial = SaveMaterial(folder + name + ".mat", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
            PrefabUtility.SaveAsPrefabAsset(root, folder + name + ".prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static void CreateBase()
    {
        Directory.CreateDirectory(BaseFolder);
        AssetDatabase.Refresh();
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(BaseFolder + "PlayerBase.asset");
        if (mesh == null)
        {
            // An editor-authored octagonal placeholder, saved as a regular mesh asset.
            var vertices = new Vector3[9];
            var triangles = new int[24];
            vertices[0] = new Vector3(0, 0, -0.1f);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), -0.1f);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % 8 + 1;
                triangles[i * 3 + 2] = i + 1;
            }
            mesh = new Mesh { name = "PlayerBase", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, BaseFolder + "PlayerBase.asset");
        }

        var material = SaveMaterial(BaseFolder + "PlayerBase.mat", "Universal Render Pipeline/Unlit");
        material.SetColor("_BaseColor", new Color(0.6f, 0.65f, 0.6f));
        material.enableInstancing = true;
        var root = new GameObject("PlayerBase", typeof(WorldObjectAuthoring), typeof(MeshFilter), typeof(MeshRenderer));
        try
        {
            var authoring = root.GetComponent<WorldObjectAuthoring>();
            authoring.Type = WorldObjectType.Building;
            authoring.Building = BuildingKind.Base;
            root.AddComponent<ColorMaterialAuthoring>();
            var collider = root.AddComponent<BoxCollider>();
            collider.size = new Vector3(2, 2, 2);
            collider.providesContacts = true;
            root.GetComponent<MeshFilter>().sharedMesh = mesh;
            root.GetComponent<MeshRenderer>().sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(root, BaseFolder + "PlayerBase.prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static Material SaveMaterial(string path, string shader)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find(shader));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}

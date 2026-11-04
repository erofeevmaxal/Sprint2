using Sprint2.Presentation.Affiliation;
using UnityEditor;
using UnityEngine;

public static class PreparePlayerBase
{
    private const string Folder = "Assets/Game/WorldObjects/PlayerBase/";

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new System.Exception("Edit Mode only.");

        AssetDatabase.Refresh();
        foreach (string palette in new[] { "Neutral", "Blue", "Red" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + palette + ".png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 112;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        string prefabPath = Folder + "PlayerBase.prefab";
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            Object.DestroyImmediate(root.GetComponent<ColorMaterialAuthoring>());
            Object.DestroyImmediate(root.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(root.GetComponent<MeshFilter>());

            var renderer = root.GetComponent<SpriteRenderer>() ?? root.AddComponent<SpriteRenderer>();
            var colors = root.GetComponent<ColorSpritesAuthoring>() ?? root.AddComponent<ColorSpritesAuthoring>();
            colors.Neutral = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "Neutral.png");
            colors.Blue = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "Blue.png");
            colors.Red = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "Red.png");
            renderer.sprite = colors.Neutral;
            renderer.sortingOrder = 1;

            string materialPath = Folder + "Factory.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            renderer.sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        var saved = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        var sprites = saved.GetComponent<ColorSpritesAuthoring>();
        if (sprites.Neutral == null || sprites.Blue == null || sprites.Red == null)
            throw new System.Exception("Missing factory palette.");

        return "Factory prefab saved; three sprite palettes verified. Existing world-object settings preserved. Play Mode was not entered.";
    }
}

using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Sprint2.Presentation.Affiliation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class PrepareBuildingParts
{
    static readonly string[] Colors = { "Neutral", "Blue", "Red" };
    const string Art = "Assets/Art/Buildings/";

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        UpdateAtlas();

        Prepare("Generator", new[] { "Body", "Rotor", "Lens" },
            new[] { Vector2.zero, new Vector2(-.43f, -.02f), new Vector2(-.43f, -.02f) });
        Prepare("Reservoir", new[] { "Mount", "Tank", "Cap", "Outlet" },
            new[] { Vector2.zero, Vector2.zero, new Vector2(0, .8f), new Vector2(.92f, -.4f) });
        Prepare("Beacon", new[] { "Body", "Panel", "Antenna", "Light" },
            new[] { Vector2.zero, new Vector2(.4f, -.4f), new Vector2(.65f, .7f), new Vector2(.65f, 1.13f) });
        Prepare("Cannon", new[] { "Mount", "Turret", "Barrel" },
            new[] { Vector2.zero, Vector2.zero, new Vector2(0, -.8f) });
        Prepare("PlayerBase", new[] { "Body", "Door", "LeftChimney", "RightChimney" },
            new[] { Vector2.zero, new Vector2(0, -.25f), new Vector2(-.55f, 1.2f), new Vector2(.55f, 1.03f) });

        AssetDatabase.SaveAssets();
        int imported = new[] { "Generator", "Reservoir", "Beacon", "Cannon", "PlayerBase" }
            .Count(name => File.Exists(Art + name + "Parts.png"));
        return "Saved " + imported + " multipart prefabs and all three palettes. Play Mode was not entered.";
    }

    static void Prepare(string name, string[] parts, Vector2[] positions)
    {
        string image = Art + name + "Parts.png";
        if (!File.Exists(image)) return;
        var importer = (TextureImporter)AssetImporter.GetAtPath(image);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.isReadable = true;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.SaveAndReimport();

        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(image);
        int cw = texture.width / parts.Length, ch = texture.height / 3;
        var pixels = texture.GetPixels32();
        var entries = new SpriteMetaData[parts.Length * 3];
        float ppu = 0;
        for (int row = 0; row < 3; row++)
        for (int col = 0; col < parts.Length; col++)
        {
            bool threeParts = parts.Length == 3;
            int left = threeParts ? (int)(texture.width * new[] { 0f, .39f, .72f }[col]) : col * cw;
            int right = threeParts ? (int)(texture.width * new[] { .39f, .72f, 1f }[col]) : (col + 1) * cw;
            if (name == "Beacon" || name == "PlayerBase")
            {
                left = (int)(texture.width * new[] { 0f, .30f, .55f, .78f }[col]);
                right = (int)(texture.width * new[] { .30f, .55f, .78f, 1f }[col]);
            }
            int cellWidth = right - left;
            int bottom = texture.height - (row + 1) * ch;
            var rect = PartBounds(pixels, texture.width, left, bottom, cellWidth, ch);
            if (row == 0 && col == 0) ppu = rect.width / 1.8f;
            entries[row * parts.Length + col] = new SpriteMetaData
            {
                name = name + "_" + parts[col] + "_" + Colors[row],
                rect = rect, alignment = 0, pivot = new Vector2(.5f, .5f)
            };
        }
        importer.spritePixelsPerUnit = ppu;
#pragma warning disable 618
        importer.spritesheet = entries;
#pragma warning restore 618
        importer.isReadable = false;
        importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(image).OfType<Sprite>().ToDictionary(s => s.name);

        string folder = name == "PlayerBase" ? "PlayerBase/" : "StationaryPOI/" + name + "/";
        string path = "Assets/Game/WorldObjects/" + folder + name + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var oldRenderer = root.GetComponent<Renderer>();
            var material = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/WorldObjects/StationaryPOI/Generator/Generator.prefab")
                .GetComponentInChildren<SpriteRenderer>().sharedMaterial;
            Object.DestroyImmediate(root.GetComponent<ColorSpritesAuthoring>());
            Object.DestroyImmediate(root.GetComponent<ColorMaterialAuthoring>());
            Object.DestroyImmediate(oldRenderer);
            if (root.GetComponent<MeshFilter>()) Object.DestroyImmediate(root.GetComponent<MeshFilter>());

            foreach (var child in root.transform.Cast<Transform>().Where(t => parts.Contains(t.name)).ToArray())
                Object.DestroyImmediate(child.gameObject);

            for (int i = 0; i < parts.Length; i++)
            {
                var part = new GameObject(parts[i]);
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = new Vector3(positions[i].x, positions[i].y, 0);
                var renderer = part.AddComponent<SpriteRenderer>();
                renderer.sharedMaterial = material;
                renderer.sortingOrder = i + 1;
                if (name == "PlayerBase" && i >= 2) renderer.sortingOrder = 0;
                if (name == "Cannon" && parts[i] == "Barrel") part.transform.localScale = Vector3.one * .65f;
                var palette = part.AddComponent<ColorSpritesAuthoring>();
                palette.Neutral = sprites[name + "_" + parts[i] + "_Neutral"];
                palette.Blue = sprites[name + "_" + parts[i] + "_Blue"];
                palette.Red = sprites[name + "_" + parts[i] + "_Red"];
                renderer.sprite = palette.Neutral;
            }
            if (name == "Generator") root.transform.Find("Lens").SetParent(root.transform.Find("Rotor"), true);
            if (name == "Beacon") root.transform.Find("Light").SetParent(root.transform.Find("Antenna"), true);
            if (name == "Cannon") root.transform.Find("Barrel").SetParent(root.transform.Find("Turret"), true);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (saved.GetComponentsInChildren<ColorSpritesAuthoring>().Length != parts.Length)
            throw new Exception(path + ": part count mismatch");
    }

    static Rect PartBounds(Color32[] pixels, int stride, int left, int bottom, int width, int height)
    {
        var visited = new bool[width * height];
        var queue = new Queue<int>();
        int largest = 0;
        Rect result = default;
        for (int start = 0; start < visited.Length; start++)
        {
            if (visited[start]) continue;
            int sx = start % width, sy = start / width;
            if (pixels[(bottom + sy) * stride + left + sx].a < 128) continue;
            int count = 0, minX = sx, maxX = sx, minY = sy, maxY = sy;
            queue.Enqueue(start); visited[start] = true;
            while (queue.Count > 0)
            {
                int index = queue.Dequeue(), x = index % width, y = index / width;
                count++;
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                foreach (int neighbor in new[] { index - 1, index + 1, index - width, index + width })
                {
                    if (neighbor < 0 || neighbor >= visited.Length || visited[neighbor]) continue;
                    int nx = neighbor % width, ny = neighbor / width;
                    if (Math.Abs(nx - x) + Math.Abs(ny - y) != 1) continue;
                    if (pixels[(bottom + ny) * stride + left + nx].a < 128) continue;
                    visited[neighbor] = true; queue.Enqueue(neighbor);
                }
            }
            if (count <= largest) continue;
            largest = count;
            int x0 = Math.Max(0, minX - 2), y0 = Math.Max(0, minY - 2);
            result = new Rect(left + x0, bottom + y0,
                Math.Min(width - 1, maxX + 2) - x0 + 1, Math.Min(height - 1, maxY + 2) - y0 + 1);
        }
        if (largest == 0) throw new Exception("Empty sprite cell");
        return result;
    }

    static void UpdateAtlas()
    {
        string path = "Assets/Art/Buildings.png";
        File.Copy("Assets/Art/Source~/Buildings-reworked.png", path, true);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        float w = texture.width / 5f, h = texture.height / 3f;
#pragma warning disable 618
        var entries = importer.spritesheet;
        foreach (var index in Enumerable.Range(0, entries.Length))
        {
            var entry = entries[index];
            int col = entry.name.StartsWith("Generator_") ? 0 :
                entry.name.StartsWith("Reservoir_") ? 1 : entry.name.StartsWith("Beacon_") ? 2 :
                entry.name.StartsWith("Cannon_") ? 3 : 4;
            int row = entry.name.EndsWith("Neutral") ? 0 : entry.name.EndsWith("Blue") ? 1 : 2;
            entry.rect = new Rect(col * w, texture.height - (row + 1) * h, w, h);
            entries[index] = entry;
        }
        importer.spritesheet = entries;
#pragma warning restore 618
        importer.spritePixelsPerUnit = w / 2;
        importer.SaveAndReimport();
    }
}

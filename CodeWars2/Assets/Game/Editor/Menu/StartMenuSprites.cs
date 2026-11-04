using System.IO;
using UnityEditor;
using UnityEngine;

namespace Sprint2.Editor
{
    internal static class StartMenuSprites
    {
        private const string Folder = "Assets/Art/UI/Presentation/Menu/Textures";

        internal static Sprite Rounded { get; private set; }
        internal static Sprite Decoration { get; private set; }

        internal static void Create()
        {
            Directory.CreateDirectory(Folder);
            Rounded = Save("Rounded", 64, point =>
            {
                float distance = Distance(point, 32, 8);
                return new Color(1, 1, 1, Mathf.Clamp01(0.5f - distance));
            }, new Vector4(10, 10, 10, 10));

            Decoration = Save("Decoration", 336, point =>
            {
                float distance = Distance(point, 105, 22);
                float alpha = distance >= -1 && distance <= 1 ? 0.6f
                    : distance > 1 && distance <= 30 ? 0.18f
                    : distance > 30 && distance <= 60 ? 0.096f : 0;
                return new Color(1, 1, 1, alpha);
            }, Vector4.zero);
        }

        private static float Distance(Vector2 point, float halfSize, float radius)
        {
            var delta = new Vector2(Mathf.Abs(point.x), Mathf.Abs(point.y))
                - Vector2.one * (halfSize - radius);
            return Vector2.Max(delta, Vector2.zero).magnitude
                + Mathf.Min(Mathf.Max(delta.x, delta.y), 0) - radius;
        }

        private static Sprite Save(string name, int size, System.Func<Vector2, Color> sample, Vector4 border)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = sample(new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f));
            }

            texture.SetPixels(pixels);
            texture.Apply();
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

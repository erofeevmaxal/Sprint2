using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sprint2.Editor
{
    internal static class NumberGlyphAssets
    {
        private const string Folder = "Assets/Game/Units/Visuals";
        public static Material Material => AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Numbers.mat");
        public static Mesh Mesh(int number) => AssetDatabase.LoadAssetAtPath<Mesh>($"{Folder}/Number{number}.asset");

        public static void Create()
        {
            Directory.CreateDirectory(Folder);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            font.RequestCharactersInTexture("123", 128, FontStyle.Bold);
            var glyphs = new CharacterInfo[3];
            for (int i = 0; i < glyphs.Length; i++)
                font.GetCharacterInfo((char)('1' + i), out glyphs[i], 128, FontStyle.Bold);

            var source = font.material.mainTexture;
            var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            var atlas = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            atlas.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            atlas.Apply();
            File.WriteAllBytes(Folder + "/Numbers.png", atlas.EncodeToPNG());
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(atlas);
            AssetDatabase.Refresh();

            var material = Material;
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, Folder + "/Numbers.mat");
            }
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Numbers.png");
            material.SetColor("_BaseColor", new Color(0.025f, 0.035f, 0.05f));
            material.SetFloat("_AlphaClip", 1);
            material.SetFloat("_Cutoff", 0.4f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);

            for (int number = 1; number <= 3; number++)
            {
                var glyph = glyphs[number - 1];
                float height = glyph.maxY - glyph.minY;
                float halfWidth = (glyph.maxX - glyph.minX) / height * 0.25f;
                var mesh = Mesh(number);
                if (mesh == null)
                {
                    mesh = new Mesh { name = "Number" + number };
                    AssetDatabase.CreateAsset(mesh, $"{Folder}/Number{number}.asset");
                }
                mesh.Clear();
                mesh.vertices = new[] { new Vector3(-halfWidth, -0.25f, 0), new Vector3(-halfWidth, 0.25f, 0),
                    new Vector3(halfWidth, 0.25f, 0), new Vector3(halfWidth, -0.25f, 0) };
                mesh.uv = new[] { glyph.uvBottomLeft, glyph.uvTopLeft, glyph.uvTopRight, glyph.uvBottomRight };
                mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
        }
    }
}

using System.IO;
using Sprint2.Programming;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    internal static class ProgrammingWorkspaceAppearance
    {
        internal static void Configure(GameObject root)
        {
            var editor = root.GetComponent<NativeProgrammingEditor>();
            var workspace = editor.Workspace;
            var background = workspace.GetComponent<Image>();
            background.sprite = Grid();
            background.type = Image.Type.Tiled;
            background.color = Color.white;
            root.GetComponentInChildren<NativeWorkspaceLayout>(true).Scale = 0.75f;

            var toolbox = workspace.Toolbox as ProgrammingToolbox;
            if (toolbox == null)
            {
                var old = workspace.Toolbox;
                var source = new SerializedObject(old);
                toolbox = old.gameObject.AddComponent<ProgrammingToolbox>();
                var target = new SerializedObject(toolbox);
                foreach (string name in new[] { "m_MenuItemPrefab", "m_MenuListContent", "m_BlockScrollList", "m_BlockContentPrefab", "m_BinArea" })
                    target.FindProperty(name).objectReferenceValue = source.FindProperty(name).objectReferenceValue;
                target.ApplyModifiedPropertiesWithoutUndo();
                var data = new SerializedObject(workspace);
                data.FindProperty("m_Toolbox").objectReferenceValue = toolbox;
                data.ApplyModifiedPropertiesWithoutUndo();
                Object.DestroyImmediate(old);
            }
            toolbox.PanelColor = Panel;
            toolbox.TextColor = Ink;
            toolbox.GetComponent<Image>().color = Panel;
            var item = toolbox.transform.Find("MenuList/MenuItem");
            var title = item.GetComponentInChildren<Text>();
            title.fontSize = 18;
            title.color = Ink;
            title.rectTransform.offsetMin = new Vector2(26, 0);
            title.rectTransform.offsetMax = new Vector2(-8, 0);
            var tip = (RectTransform)item.Find("ColorTip");
            tip.sizeDelta = new Vector2(6, -22);
            tip.anchoredPosition = new Vector2(10, 0);
            var flyout = toolbox.transform.Find("BlockScrollList");
            flyout.GetComponent<Image>().color = Panel;

            var toolboxRect = (RectTransform)toolbox.transform;
            toolboxRect.anchorMin = new Vector2(1, 0);
            toolboxRect.anchorMax = Vector2.one;
            toolboxRect.pivot = new Vector2(1, 0.5f);
            toolboxRect.anchoredPosition = Vector2.zero;
            var flyoutRect = (RectTransform)flyout;
            flyoutRect.anchorMin = Vector2.zero;
            flyoutRect.anchorMax = new Vector2(0, 1);
            flyoutRect.pivot = new Vector2(1, 0.5f);
            flyoutRect.anchoredPosition = Vector2.zero;

            var scrollRect = workspace.CodingArea.GetComponentInParent<ScrollRect>().GetComponent<RectTransform>();
            scrollRect.offsetMin = Vector2.zero;
            scrollRect.offsetMax = new Vector2(-toolboxRect.rect.width, 0);
        }

        internal static void Fields()
        {
            var settings = BlockViewSettings.Get();
            foreach (var prefab in new[] { settings.PrefabFieldLabel, settings.PrefabFieldInput, settings.PrefabFieldVariable })
            {
                string path = AssetDatabase.GetAssetPath(prefab);
                var root = PrefabUtility.LoadPrefabContents(path);
                foreach (var text in root.GetComponentsInChildren<Text>(true)) text.color = Ink;
                foreach (var input in root.GetComponentsInChildren<InputField>(true)) input.image.color = Line;
                foreach (var dropdown in root.GetComponentsInChildren<Dropdown>(true)) dropdown.image.color = Line;
                foreach (var button in root.GetComponentsInChildren<Button>(true)) button.image.color = Line;
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Sprite Grid()
        {
            const string path = "Assets/Art/UI/Programming/UI/Textures/Grid.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var texture = new Texture2D(24, 24, TextureFormat.RGBA32, false);
            var pixels = new Color[24 * 24];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Work;
            pixels[12 * 24 + 12] = Line;
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

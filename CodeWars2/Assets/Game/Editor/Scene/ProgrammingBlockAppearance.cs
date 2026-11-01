using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    internal static class ProgrammingBlockAppearance
    {
        public static void Configure()
        {
            string[] folders = { "Assets/ThirdParty/UBlockly/Source/UGUI/Prefabs/BlockTemplates",
                "Assets/Game/Programming/Blocks/Prefabs" };
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", folders))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                Configure(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        internal static void Configure(GameObject root)
        {
            foreach (var text in root.GetComponentsInChildren<Text>(true))
                text.color = ProgrammingUiStyle.Ink;
            foreach (var input in root.GetComponentsInChildren<InputField>(true))
                input.image.color = ProgrammingUiStyle.Line;
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                button.image.color = ProgrammingUiStyle.Line;
            foreach (var dropdown in root.GetComponentsInChildren<Dropdown>(true))
                dropdown.image.color = ProgrammingUiStyle.Line;

            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                bool background = image is CustomMeshImage || image.GetComponent<ConnectionView>() != null;
                if (!background) continue;

                var outline = image.GetComponent<Outline>();
                if (outline == null) outline = image.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.04f, 0.06f, 0.04f, 0.3f);
                outline.effectDistance = new Vector2(0.6f, -0.6f);
                outline.useGraphicAlpha = true;
            }
        }
    }
}

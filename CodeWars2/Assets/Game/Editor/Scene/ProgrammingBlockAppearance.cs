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
                foreach (var image in root.GetComponentsInChildren<Image>(true))
                {
                    bool background = image is CustomMeshImage || image.GetComponent<ConnectionView>() != null;
                    if (!background) continue;
                    var outline = image.GetComponent<Outline>();
                    if (outline == null) outline = image.gameObject.AddComponent<Outline>();
                    outline.effectColor = new Color(0.08f, 0.10f, 0.14f, 0.8f);
                    outline.effectDistance = new Vector2(1.5f, -1.5f);
                    outline.useGraphicAlpha = true;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}

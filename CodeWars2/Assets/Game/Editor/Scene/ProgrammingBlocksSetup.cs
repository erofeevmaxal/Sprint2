using System.Collections.Generic;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static class ProgrammingBlocksSetup
    {
        private const string Folder = "Assets/Game/Programming/Blocks/Prefabs/";

        [MenuItem("Sprint2/Rebuild Program Command Blocks")]
        public static void Rebuild() => RebuildCatalog(false);

        public static void RebuildCatalog(bool rebuildAll)
        {
            var changed = new HashSet<string>
            {
                "unit_create", "unit_wait", "unit_repeat", "unit_take_paint", "unit_compare", "unit_self", "unit_entity_position",
                "unit_entity_type", "unit_nearby", "unit_list_get", "unit_list_count"
            };

            foreach (string retired in new[] { "unit_start", "unit_forward", "unit_move" })
                AssetDatabase.DeleteAsset(Folder + "Block_" + retired + ".prefab");

            Blockly.Dispose();
            Blockly.Init();

            var settings = BlockResMgr.Get();
            var workspace = new Workspace();
            settings.ClearBlockViewPrefabs();

            try
            {
                foreach (string type in BlockFactory.Instance.GetAllBlockDefinitions().Keys)
                {
                    string path = Folder + "Block_" + type + ".prefab";
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

                    if (rebuildAll || changed.Contains(type) || prefab == null)
                    {
                        prefab = SaveBlock(workspace, type);
                    }

                    settings.AddBlockViewPrefab(prefab);
                }

                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                workspace.Dispose();
            }

            string shellPath = ProgrammingShellAssets.PrefabPath;
            var shell = PrefabUtility.LoadPrefabContents(shellPath);
            try
            {
                var image = shell.GetComponentInChildren<RawImage>(true);
                MapSelectionAssets.Configure(image.transform);
                ProgramRequestAssets.Configure(image.transform);
                PrefabUtility.SaveAsPrefabAsset(shell, shellPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(shell); }
        }

        private static GameObject SaveBlock(Workspace workspace, string type)
        {
            var view = BlockViewBuilder.BuildBlockView(workspace.NewBlock(type));
            try
            {
                if (type is "unit_map_object" or "unit_map_point" or "unit_map_area")
                    MapSelectionBlockAppearance.Configure(view);
                ProgrammingBlockAppearance.Configure(view);
                return PrefabUtility.SaveAsPrefabAsset(view, Folder + "Block_" + type + ".prefab");
            }
            finally { Object.DestroyImmediate(view); }
        }
    }
}

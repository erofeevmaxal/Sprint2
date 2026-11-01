using System.Collections.Generic;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;

namespace Sprint2.Editor
{
    public static class ProgrammingBlocksSetup
    {
        [MenuItem("Sprint2/Rebuild Program Command Blocks")]
        public static void Rebuild()
        {
            const string folder = "Assets/Game/Programming/Blocks/Prefabs/";
            var changed = new HashSet<string>
            {
                "unit_state", "unit_change_state", "unit_move_seconds", "unit_move_distance", "unit_turn"
            };

            foreach (string retired in new[] { "unit_start", "unit_forward", "unit_move" })
                AssetDatabase.DeleteAsset(folder + "Block_" + retired + ".prefab");

            Blockly.Dispose();
            Blockly.Init();

            var settings = BlockResMgr.Get();
            var workspace = new Workspace();
            settings.ClearBlockViewPrefabs();

            try
            {
                foreach (string type in BlockFactory.Instance.GetAllBlockDefinitions().Keys)
                {
                    string path = folder + "Block_" + type + ".prefab";
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

                    if (changed.Contains(type) || prefab == null)
                    {
                        var view = BlockViewBuilder.BuildBlockView(workspace.NewBlock(type));
                        ProgrammingBlockAppearance.Configure(view);
                        prefab = PrefabUtility.SaveAsPrefabAsset(view, path);
                        Object.DestroyImmediate(view);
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
        }
    }
}

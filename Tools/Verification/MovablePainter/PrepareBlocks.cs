using System;
using System.Linq;
using Sprint2.Programming;
using UBlockly;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class PreparePainterBlocks
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit Mode only.");
        AssetDatabase.Refresh();
        Blockly.Dispose();
        Blockly.Init();
        var settings = AssetDatabase.LoadAssetAtPath<BlockResMgr>("Assets/ThirdParty/UBlockly/UserData/Resources/BlockResSettings.asset");
        string[] names = { "unit_map_object", "unit_nearest_painter", "unit_object_near", "unit_launch_object", "unit_launch_nearest", "unit_move_to_object", "unit_navigate_to_object", "unit_action_succeeded" };
        var workspace = new Workspace();
        foreach (string type in names)
        {
            var block = workspace.NewBlock(type);
            var view = BlockViewBuilder.BuildBlockView(block);
            foreach (var label in view.GetComponentsInChildren<Text>(true))
            {
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.color = new Color(0.11f, 0.17f, 0.10f);
            }
            if (type == "unit_map_object")
            {
                var old = view.GetComponentsInChildren<FieldInputView>(true).Single();
                var root = old.gameObject;
                var input = root.GetComponentInChildren<InputField>(true);
                var buttonObject = input.gameObject;
                var background = input.targetGraphic;
                var label = input.textComponent;
                Object.DestroyImmediate(input);
                var button = buttonObject.AddComponent<Button>();
                button.targetGraphic = background;
                label.color = new Color(0.9f, 0.95f, 0.92f);
                label.raycastTarget = false;

                var field = root.AddComponent<MapObjectFieldView>();
                var serialized = new SerializedObject(field);
                serialized.FindProperty("m_ViewTransform").objectReferenceValue = root.GetComponent<RectTransform>();
                serialized.FindProperty("m_Parent").objectReferenceValue = old.Parent;
                serialized.FindProperty("m_Previous").objectReferenceValue = old.Previous;
                serialized.FindProperty("m_Next").objectReferenceValue = old.Next;
                serialized.FindProperty("m_Button").objectReferenceValue = button;
                serialized.FindProperty("m_Label").objectReferenceValue = label;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                foreach (var parent in view.GetComponentsInChildren<BaseView>(true))
                {
                    var properties = new SerializedObject(parent);
                    var property = properties.GetIterator();
                    while (property.Next(true))
                        if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == old)
                            property.objectReferenceValue = field;
                    properties.ApplyModifiedPropertiesWithoutUndo();
                }
                Object.DestroyImmediate(old);
            }
            string path = "Assets/Game/Programming/Blocks/Prefabs/" + view.name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(view, path);
            settings.AddBlockViewPrefab(prefab);
            Object.DestroyImmediate(view);
        }
        workspace.Dispose();
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        return "Saved eight block prefabs, including map selection, explicit/nearest launch, distance, direct/navigation movement and action outcome.";
    }
}

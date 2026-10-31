using Sprint2.Programming;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static class ProgrammingDialogSetup
    {
        private const string Folder = "Assets/ThirdParty/UBlockly/Source/UGUI/Prefabs/Dialogs/";

        [MenuItem("Sprint2/Update Compact Field Dialogs")]
        public static void Create()
        {
            CreateDropdown();
            CreateInput(false);
            CreateInput(true);
            AssetDatabase.SaveAssets();
        }

        private static GameObject Root(string name, out RectTransform panel)
        {
            var root = MenuAssets.Box(name, null, Vector2.zero, Vector2.zero, Color.clear);
            Stretch(root, 0);
            panel = MenuAssets.Box("Panel", root, new Vector2(280, 90), Vector2.zero,
                ProgrammingUiStyle.Panel);
            panel.pivot = new Vector2(0, 1);
            root.gameObject.AddComponent<CompactFieldPopup>().Panel = panel;
            return root.gameObject;
        }

        private static void CreateDropdown()
        {
            var root = Root("Dialog_field_dropdown", out var panel);
            var dialog = root.AddComponent<FieldDropdownDialog>();
            var viewport = MenuAssets.Box("Viewport", panel, Vector2.zero, Vector2.zero, Color.clear);
            Stretch(viewport, 8);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 2;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24;

            var item = MenuAssets.Button("Option", content, "", Vector2.zero,
                ProgrammingUiStyle.Line, Vector2.zero);
            item.gameObject.AddComponent<LayoutElement>().preferredHeight = 36;
            var text = item.GetComponentInChildren<Text>();
            Stretch(text.rectTransform, 6);
            text.alignment = TextAnchor.MiddleLeft;
            text.fontSize = 16;
            item.gameObject.SetActive(false);
            var data = new SerializedObject(dialog);
            data.FindProperty("m_ItemPrefab").objectReferenceValue = item.gameObject;
            data.FindProperty("m_Panel").objectReferenceValue = panel;
            data.ApplyModifiedPropertiesWithoutUndo();
            Save(root, "FieldDialogs/Dialog_field_dropdown.prefab");
        }

        private static void CreateInput(bool variable)
        {
            var root = Root(variable ? "Dialog_variable_name" : "Dialog_field_number", out var panel);
            BaseDialog dialog = variable ? root.AddComponent<VariableNameDialog>() : root.AddComponent<FieldNumberDialog>();
            var label = MenuAssets.Label("Label", panel, "Значение · Enter — применить", 14,
                new Vector2(256, 24), Vector2.zero, Color.white);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 1);
            label.rectTransform.anchoredPosition = new Vector2(0, -18);
            var inputObject = DefaultControls.CreateInputField(new DefaultControls.Resources());
            inputObject.name = "Input";
            inputObject.transform.SetParent(panel, false);
            var rect = (RectTransform)inputObject.transform;
            Stretch(rect, 12);
            rect.offsetMax = new Vector2(-12, -36);
            var input = inputObject.GetComponent<InputField>();
            input.image.color = ProgrammingUiStyle.Line;
            input.lineType = InputField.LineType.SingleLine;
            foreach (var text in input.GetComponentsInChildren<Text>(true))
            {
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = 18;
                text.color = ProgrammingUiStyle.Ink;
            }
            var data = new SerializedObject(dialog);
            data.FindProperty("m_Input").objectReferenceValue = input;
            data.FindProperty("m_CommitOnDismiss").boolValue = true;
            if (variable) data.FindProperty("m_InputLabel").objectReferenceValue = label;
            data.ApplyModifiedPropertiesWithoutUndo();
            Save(root, variable ? "Dialog_variable_name.prefab" : "FieldDialogs/Dialog_field_number.prefab");
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
        }

        private static void Save(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, Folder + path);
            Object.DestroyImmediate(root);
        }
    }
}

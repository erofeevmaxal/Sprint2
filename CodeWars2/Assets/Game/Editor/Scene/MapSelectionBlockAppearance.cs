using System.Linq;
using Sprint2.Programming;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    internal static class MapSelectionBlockAppearance
    {
        internal static void Configure(GameObject view)
        {
            var oldField = view.GetComponentsInChildren<FieldInputView>(true).Single();
            var root = oldField.gameObject;
            var input = root.GetComponentInChildren<InputField>(true);
            var background = input.targetGraphic;
            var label = input.textComponent;
            var buttonObject = input.gameObject;
            Object.DestroyImmediate(input);

            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = background;
            label.raycastTarget = false;
            var field = root.AddComponent<MapObjectFieldView>();
            var serialized = new SerializedObject(field);
            serialized.FindProperty("m_ViewTransform").objectReferenceValue = root.GetComponent<RectTransform>();
            serialized.FindProperty("m_Parent").objectReferenceValue = oldField.Parent;
            serialized.FindProperty("m_Previous").objectReferenceValue = oldField.Previous;
            serialized.FindProperty("m_Next").objectReferenceValue = oldField.Next;
            serialized.FindProperty("m_Button").objectReferenceValue = button;
            serialized.FindProperty("m_Label").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            foreach (var parent in view.GetComponentsInChildren<BaseView>(true))
            {
                var properties = new SerializedObject(parent);
                var property = properties.GetIterator();
                while (property.Next(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == oldField)
                        property.objectReferenceValue = field;
                properties.ApplyModifiedPropertiesWithoutUndo();
            }
            Object.DestroyImmediate(oldField);
        }
    }
}

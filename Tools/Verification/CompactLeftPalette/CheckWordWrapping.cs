using System;
using System.Reflection;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class CheckWordWrapping
{
    public static string Run()
    {
        const string path = "Assets/Game/Programming/Blocks/Prefabs/Block_unit_map_object.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var label = root.GetComponentInChildren<FieldLabelView>(true);
            label.InitComponents();
            var text = label.GetComponentInChildren<Text>(true);
            int originalSize = text.fontSize;
            var measure = typeof(FieldLabelView).GetMethod("CalculateSize", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (string source in new[] { "Объект", "Исследовать область вокруг выбранной точки", "Перепрограммирование" })
            {
                text.text = source;
                label.Size = (Vector2)measure.Invoke(label, null);
                if (text.text.Replace('\n', ' ') != source)
                    throw new Exception("A word was split: " + source);
                if (source == "Объект" && text.text.Contains("\n"))
                    throw new Exception("Object label split into lines.");
                if (source == "Перепрограммирование" && text.fontSize >= originalSize)
                    throw new Exception("Long word font was not reduced.");
                foreach (string line in text.text.Split('\n'))
                {
                    var generation = text.GetGenerationSettings(Vector2.zero);
                    float width = text.cachedTextGeneratorForLayout.GetPreferredWidth(line, generation) / text.pixelsPerUnit;
                    if (width > text.rectTransform.rect.width + 0.1f)
                        throw new Exception("Text exceeds its rectangle: " + source);
                }
                Vector2 size = label.Size;
                label.Size = (Vector2)measure.Invoke(label, null);
                if ((label.Size - size).sqrMagnitude > 0.01f)
                    throw new Exception("Repeated layout changes size.");
            }
            return "PASS: Object stays whole, phrases wrap between words, long words shrink, text fits, repeated layout is stable.";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

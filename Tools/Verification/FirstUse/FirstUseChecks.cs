using System;
using System.Collections.Generic;
using System.Reflection;
using Sprint2.Programming.Rules;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class FirstUseChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only");
        var editor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Game/Prefabs/RuleEditor.prefab")).GetComponent<RuleEditor>();
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        var type = typeof(RuleEditor);
        var tips = type.GetNestedType("Tip", BindingFlags.NonPublic);
        var message = type.GetMethod("Message", BindingFlags.NonPublic | BindingFlags.Static);
        var show = type.GetMethod("ShowFirstUse", hidden);
        var hide = type.GetMethod("HideHint", hidden);
        var texts = new HashSet<string>();

        try
        {
            ((RectTransform)editor.transform).sizeDelta = new Vector2(1024, 768);
            foreach (var tip in Enum.GetValues(tips))
            {
                var text = (string)message.Invoke(null, new[] { tip });
                if (string.IsNullOrWhiteSpace(text) || !texts.Add(text)) throw new Exception(tip.ToString());
                show.Invoke(editor, new object[] { text });
                var hint = editor.Hint;
                var box = (RectTransform)hint.transform.parent;
                if (!box.gameObject.activeSelf || hint.text != text || hint.rectTransform.rect.height < hint.preferredHeight ||
                    box.rect.height < hint.preferredHeight || box.rect.width > 1024) throw new Exception("Bounds " + tip);
                hide.Invoke(editor, null);
                if (box.gameObject.activeSelf || hint.fontSize != 14) throw new Exception("Restore " + tip);
            }
            if (texts.Count != 11) throw new Exception("Missing tips");
            return "OK: 11 unique tips, prefab bounds and tooltip restoration";
        }
        finally
        {
            Object.DestroyImmediate(editor.gameObject);
        }
    }
}

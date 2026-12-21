using System;
using System.Reflection;
using Sprint2.Presentation.Audio;
using Sprint2.Presentation.Menu;
using Sprint2.Presentation.Simulation;
using Sprint2.Programming.Rules;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CodingTimeChecks
{
    static void Check(bool ok, string detail)
    {
        if (!ok) throw new Exception(detail);
    }

    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only");
        var shell = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/ProgrammingShell.prefab");
        var audio = shell.GetComponent<MatchSounds>();
        foreach (var clip in new[] {audio.Codingtime, audio.Countdown, audio.Fight, audio.HintPopup})
            Check(clip && clip.length > 0 && clip.length < 1 && AssetDatabase.GetAssetPath(clip).EndsWith(".ogg"), "Cue " + clip);
        var view = shell.GetComponent<MatchControlsView>();
        Check(view.CodingFont && view.CodingFont.name == "RussoOne-Regular", "Font " + view.CodingFont);
        Check(view.Editor.HintPointer, "Nested pointer");

        var menu = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Game/Presentation/Menu/Prefabs/StartMenu.prefab").GetComponent<StartMenuView>();
        Check(menu.MusicLevel && menu.EffectsLevel, "Volume labels");
        foreach (var button in new[] {menu.MusicDown, menu.MusicUp, menu.EffectsDown, menu.EffectsUp})
            Check(button && button.targetGraphic && button.transform.parent == menu.MainPanel.transform, "Volume button");

        var editor = Object.Instantiate(view.Editor.gameObject).GetComponent<RuleEditor>();
        try
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(RuleEditor);
            var tip = Enum.Parse(type.GetNestedType("Tip", BindingFlags.NonPublic), "Editor");
            var message = type.GetMethod("Message", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new[] {tip});
            var box = (RectTransform)editor.Hint.transform.parent;
            foreach (int width in new[] { 768, 1024, 1440 })
            {
                ((RectTransform)editor.transform).sizeDelta = new Vector2(width, 704);
                type.GetMethod("ShowFirstUse", flags).Invoke(editor, new[] {message});
                type.GetMethod("PointToEditor", flags).Invoke(editor, null);
                var panel = editor.Panel;
                var delta = box.anchoredPosition - panel.anchoredPosition;
                Check(editor.HintPointer.gameObject.activeSelf && box.anchoredPosition.x >= 0 &&
                    box.anchoredPosition.x + box.rect.width <= width &&
                    (delta.x >= panel.rect.width || -delta.y >= panel.rect.height), "Pointer " + width);
                type.GetMethod("HideHint", flags).Invoke(editor, null);
                Check(!editor.HintPointer.gameObject.activeSelf, "Pointer hidden");
            }
        }
        finally { Object.DestroyImmediate(editor.gameObject); }
        return "OK - four cues, font, menu controls and editor hint at 768, 1024, 1440";
    }
}

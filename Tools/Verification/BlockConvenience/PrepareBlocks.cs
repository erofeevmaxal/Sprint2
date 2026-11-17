using System;
using System.Linq;
using Sprint2.Editor;
using Sprint2.Programming;
using UBlockly.UGUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class PrepareBlocks
{
    private const string ShellPath = "Assets/Game/Prefabs/ProgrammingShell.prefab";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
        AssetDatabase.Refresh();
        ProgrammingBlocksSetup.RebuildCatalog(true);

        // The shell embeds the editor, so configure its saved instance as well as the standalone prefab.
        foreach (string path in new[] { "Assets/Game/Prefabs/ProgrammingEditor.prefab", ShellPath })
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (var editor in root.GetComponentsInChildren<NativeProgrammingEditor>(true)) Configure(editor);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        string statePath = "Assets/Game/Programming/Blocks/Prefabs/Block_unit_state.prefab";
        var state = PrefabUtility.LoadPrefabContents(statePath);
        try
        {
            var image = state.GetComponent<CustomMeshImage>();
            var settings = new SerializedObject(image);
            settings.FindProperty("m_HeaderRadius").floatValue = 12;
            settings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(state, statePath);
        }
        finally { PrefabUtility.UnloadPrefabContents(state); }

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/ThirdParty/UBlockly/Source/UGUI/Prefabs/Dialogs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.Contains("proceduredef")) continue;
            var dialog = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var component = dialog.GetComponent<ProcedureDefinitionMutatorDialog>();
                if (component == null) continue;
                var settings = new SerializedObject(component);
                settings.FindProperty("m_CommandsOnly").boolValue = true;
                settings.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(dialog, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(dialog); }
        }
        AssetDatabase.SaveAssets();
        string robotPath = "Assets/Game/Match/Prefabs/RobotBody.prefab";
        var robot = PrefabUtility.LoadPrefabContents(robotPath);
        try { PrefabUtility.SaveAsPrefabAsset(robot, robotPath); }
        finally { PrefabUtility.UnloadPrefabContents(robot); }
        return "Saved block prefabs, selection UI, rounded state header and command group dialog. No Play Mode.";
    }

    private static void Configure(NativeProgrammingEditor editor)
    {
        var selection = editor.GetComponent<ProgramBlockSelection>();
        if (selection == null) selection = editor.gameObject.AddComponent<ProgramBlockSelection>();
        selection.Editor = editor;
        var frame = editor.transform.Find("BlockSelectionFrame") as RectTransform;
        if (frame == null)
        {
            frame = new GameObject("BlockSelectionFrame", typeof(RectTransform), typeof(Image), typeof(Outline)).GetComponent<RectTransform>();
            frame.SetParent(editor.transform, false);
        }
        frame.anchorMin = frame.anchorMax = ((RectTransform)editor.transform).pivot;
        frame.pivot = Vector2.zero;
        var image = frame.GetComponent<Image>();
        image.color = new Color(1, 0.94f, 0.35f, 0.08f);
        image.raycastTarget = false;
        var outline = frame.GetComponent<Outline>();
        outline.effectColor = new Color(1, 0.94f, 0.35f);
        outline.effectDistance = new Vector2(1, -1);
        frame.gameObject.SetActive(false);
        selection.SelectionFrame = frame;
    }
}

using System;
using System.Reflection;
using Sprint2.Editor;
using Sprint2.Programming;
using UnityEditor;
using UnityEngine;

public static class ApplyLayout
{
    public static string Run()
    {
        const string path = "Assets/Game/Prefabs/ProgrammingEditor.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var appearance = typeof(ProgrammingToolsSetup).Assembly.GetType("Sprint2.Editor.ProgrammingWorkspaceAppearance");
            appearance.GetMethod("Configure", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { root });
            ProgrammingHeaderLayout.ApplyEditor(root);

            var panel = root.GetComponent<ProgrammingToolboxPanel>();
            var rect = (RectTransform)panel.Toolbox.transform;
            if (rect.rect.width != 136 || panel.Toggle.transform.parent != rect.parent)
                throw new Exception("Palette width or toggle parent is incorrect.");
            if (root.transform.Find("CodeToolbar/BlocksToggle") != null || panel.Caption.text != "◀")
                throw new Exception("Old Blocks button remains.");

            panel.TogglePanel();
            if (panel.Toolbox.gameObject.activeSelf || !panel.Toggle.gameObject.activeSelf || panel.Caption.text != "▶")
                throw new Exception("Collapsed palette has no expand button.");
            panel.TogglePanel();
            if (!panel.Toolbox.gameObject.activeSelf || panel.Caption.text != "◀")
                throw new Exception("Palette did not reopen.");

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return "PASS: 136-wide left palette, edge triangle, collapse/expand, no toolbar Blocks button. Prefab saved.";
    }
}

using System;
using System.Reflection;
using Sprint2.Programming;
using UnityEditor;
using UnityEngine;

public static class CheckLayout
{
    public static string Run()
    {
        var root = PrefabUtility.LoadPrefabContents("Assets/Game/Prefabs/ProgrammingShell.prefab");
        try
        {
            var menu = root.GetComponent<ProgrammingMenu>();
            var panel = menu.Editor.GetComponent<ProgrammingToolboxPanel>();
            var layout = root.GetComponent<MatchViewLayout>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(ProgrammingMenu).GetField("toolbox", flags).SetValue(menu, panel);
            typeof(ProgrammingMenu).GetField("viewLayout", flags).SetValue(menu, layout);
            var apply = typeof(ProgrammingMenu).GetMethod("ApplyLayout", flags);
            float split = menu.Splitter.Position;

            Require(root.transform.Find("MatchControls") == null, "Bottom bar remains");
            Require(root.transform.Find("Header/Title") == null, "Title remains");
            Require(root.transform.Find("Header/MatchControls/Ready") == null, "Ready button still present");
            Require(root.transform.Find("Header/MatchControls/RoundTimer") != null, "Timer missing");
            Require(((RectTransform)root.transform.Find("Content")).offsetMin.y == 0, "Bottom gap remains");
            var header = (RectTransform)root.transform.Find("Header");
            var content = (RectTransform)root.transform.Find("Content");
            Require(content.offsetMax.y == -header.rect.height, "Content overlaps header");
            Require(menu.Editor.transform.Find("CodeToolbar/BlocksToggle") == null, "Old blocks button remains");
            Require(panel.Toggle.transform.parent == panel.Toolbox.transform.parent, "Arrow is not beside palette");
            Require(panel.Caption.text == "›", "Open palette arrow caption is wrong");

            var toolbox = (RectTransform)panel.Toolbox.transform;
            var flyout = (RectTransform)toolbox.Find("BlockScrollList");
            Require(toolbox.anchorMin.x == 1 && toolbox.pivot.x == 1, "Toolbox is not right-docked");
            Require(flyout.anchorMax.x == 0 && flyout.pivot.x == 1, "Flyout does not expand left");

            apply.Invoke(menu, null);
            Require(!layout.SimulationPanel.gameObject.activeSelf, "Open toolbox shows field");
            Require(menu.Splitter.EditorPanel.anchorMax.x == 1, "Editor is not full width");
            panel.TogglePanel();
            apply.Invoke(menu, null);
            Require(panel.Toggle.gameObject.activeInHierarchy, "Closed palette hides its arrow");
            Require(panel.Caption.text == "‹", "Closed palette arrow caption is wrong");
            Require(((RectTransform)panel.Toggle.transform).anchoredPosition.x == -18, "Closed arrow is not at right edge");
            Require(layout.SimulationPanel.gameObject.activeSelf, "Closing toolbox did not restore field");
            Require(Mathf.Approximately(menu.Splitter.EditorPanel.anchorMax.x, split), "Split position was lost");
            panel.TogglePanel();
            apply.Invoke(menu, null);
            Require(!layout.SimulationPanel.gameObject.activeSelf, "Reopening toolbox shows field");
            Require(menu.Splitter.Position == split, "Saved split changed");
            return "PASS: header controls, freed bottom space, right docking, left flyout, field hiding and split restoration.";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

using System;
using System.Reflection;
using Sprint2.Presentation.Menu;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class PrepareMenu
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode required.");
        return Save();
    }

    public static string Save()
    {
        const string path = "Assets/Game/Presentation/Menu/Prefabs/StartMenu.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var menu = root.GetComponent<StartMenuView>();
            UnityEngine.Object.DestroyImmediate(menu.SoloModePanel);
            typeof(Sprint2.Editor.StartMenuSceneSetup).Assembly
                .GetType("Sprint2.Editor.StartMenuPrefab", true)
                .GetMethod("SoloModes", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { menu });
            menu.PlayButton.GetComponentInChildren<Text>().text = "Далее";
            var select = typeof(StartMenuView).GetMethod("SelectMode", BindingFlags.Instance | BindingFlags.NonPublic);
            var modeType = select.GetParameters()[0].ParameterType;
            bool oldAccumulation = Sprint2.Match.SoloSession.Accumulation;
            bool oldSandbox = Sprint2.Match.SoloSession.Sandbox;
            foreach (string mode in new[] { "Standard", "Sandbox" })
            {
                select.Invoke(menu, new[] { Enum.Parse(modeType, mode) });
                if (string.IsNullOrWhiteSpace(menu.SoloModeDescription.text) ||
                    oldAccumulation != Sprint2.Match.SoloSession.Accumulation ||
                    oldSandbox != Sprint2.Match.SoloSession.Sandbox)
                    throw new Exception("Selecting a mode must show a description without changing the session.");
            }
            select.Invoke(menu, new[] { Enum.Parse(modeType, "Standard") });
            menu.SoloModePanel.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return "Saved separate mode selection and start button.";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}

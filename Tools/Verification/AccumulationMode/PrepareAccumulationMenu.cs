using System;
using System.Reflection;
using Sprint2.Presentation.Menu;
using UnityEditor;

public static class PrepareAccumulationMenu
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only.");
        const string path = "Assets/Game/Presentation/Menu/Prefabs/StartMenu.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var menu = root.GetComponent<StartMenuView>();
            if (menu.SoloModePanel == null)
            {
                typeof(Sprint2.Editor.StartMenuSceneSetup).Assembly.GetType("Sprint2.Editor.StartMenuPrefab", true)
                    .GetMethod("SoloModes", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { menu });
            }
            menu.SoloModePanel.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return "Solo mode selection saved in StartMenu prefab.";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}

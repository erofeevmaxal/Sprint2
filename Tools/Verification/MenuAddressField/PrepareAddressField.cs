using System;
using System.Reflection;
using Sprint2.Presentation.Menu;
using UnityEditor;
using UnityEngine;

public static class PrepareAddressField
{
    public static string Save()
    {
        const string path = "Assets/Game/Presentation/Menu/Prefabs/StartMenu.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var menu = root.GetComponent<StartMenuView>();
            UnityEngine.Object.DestroyImmediate(menu.ConnectionPanel);
            typeof(Sprint2.Editor.StartMenuSceneSetup).Assembly
                .GetType("Sprint2.Editor.StartMenuPrefab", true)
                .GetMethod("Connection", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { menu });
            if (menu.HostAddress == null || menu.HostAddress.textComponent == null ||
                !menu.HostAddress.image.raycastTarget || menu.HostAddress.placeholder != null)
                throw new Exception("Expected visible editable IP field without an example.");
            menu.ConnectionPanel.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return "Saved framed IP input with label and caret, without an example.";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}

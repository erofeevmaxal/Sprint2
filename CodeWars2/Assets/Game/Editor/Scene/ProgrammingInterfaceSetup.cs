using Sprint2.Programming;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static class ProgrammingInterfaceSetup
    {
        [MenuItem("Sprint2/Update Programming Interface")]
        public static void Create()
        {
            const string path = "Assets/Game/Prefabs/LobbyMenu.prefab";
            var lobby = PrefabUtility.LoadPrefabContents(path);
            Configure(lobby);
            PrefabUtility.SaveAsPrefabAsset(lobby, path);
            PrefabUtility.UnloadPrefabContents(lobby);
            NumberedCubeAssets.Create();
            ProgrammingBlockAppearance.Configure();
            AssetDatabase.SaveAssets();
        }

        public static void Configure(GameObject lobby)
        {
            var menu = lobby.GetComponent<ProgrammingMenu>();
            var oldButton = menu.Hud.transform.Find("Editor");
            if (oldButton != null) Object.DestroyImmediate(oldButton.gameObject);
            var previous = lobby.transform.Find("EditorSplitter");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);

            var handle = MenuAssets.Box("EditorSplitter", lobby.transform, new Vector2(24, 0),
                Vector2.zero, Color.clear);
            handle.anchorMin = new Vector2(0.5f, 0);
            handle.anchorMax = new Vector2(0.5f, 1);
            handle.anchoredPosition = Vector2.zero;
            var line = MenuAssets.Box("Line", handle, new Vector2(3, 0),
                Vector2.zero, new Color(0.24f, 0.33f, 0.45f));
            line.anchorMin = new Vector2(0.5f, 0);
            line.anchorMax = new Vector2(0.5f, 1);
            line.GetComponent<Image>().raycastTarget = false;
            menu.Splitter = handle.gameObject.AddComponent<ProgrammingSplitter>();
            menu.Splitter.EditorPanel = (RectTransform)menu.Editor.transform;
            menu.Splitter.Sidebar = (RectTransform)menu.Hud.transform;

            for (int i = 0; i < menu.Editor.UnitButtons.Length; i++)
                menu.Editor.UnitButtons[i].GetComponentInChildren<Text>().text = $"Кубик {i + 1}  [{i + 1}]";
            handle.gameObject.SetActive(false);
            CompactMatchHudSetup.Configure(lobby);
        }
    }
}

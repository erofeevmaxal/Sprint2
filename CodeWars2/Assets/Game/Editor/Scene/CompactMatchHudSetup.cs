using Sprint2.Programming;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static class CompactMatchHudSetup
    {
        [MenuItem("Sprint2/Update Compact Match HUD")]
        public static void UpdatePrefab()
        {
            ProgrammingToolsSetup.UpdatePrefab();
            const string path = "Assets/Game/Prefabs/LobbyMenu.prefab";
            var lobby = PrefabUtility.LoadPrefabContents(path);
            Configure(lobby);
            PrefabUtility.SaveAsPrefabAsset(lobby, path);
            PrefabUtility.UnloadPrefabContents(lobby);
            AssetDatabase.SaveAssets();
        }

        public static void Configure(GameObject lobby)
        {
            var menu = lobby.GetComponent<ProgrammingMenu>();
            var tools = menu.Editor.GetComponent<ProgrammingToolsTab>();
            if (menu.LeaveButton != null && menu.LeaveButton != tools.MenuButton)
                Object.DestroyImmediate(menu.LeaveButton.gameObject);
            menu.LeaveButton = tools.MenuButton;

            var hud = (RectTransform)menu.Hud.transform;
            hud.anchorMin = hud.anchorMax = hud.pivot = Vector2.one;
            hud.anchoredPosition = new Vector2(-16, -16);
            hud.sizeDelta = new Vector2(220, 48);
            menu.Hud.GetComponent<Image>().enabled = false;
            menu.Status.gameObject.SetActive(false);

            var button = (RectTransform)menu.ActionButton.transform;
            button.anchorMin = Vector2.zero;
            button.anchorMax = Vector2.one;
            button.offsetMin = button.offsetMax = Vector2.zero;
            menu.ActionCaption.text = "Готов";
            hud.SetAsLastSibling();
        }
    }
}

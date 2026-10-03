using Sprint2.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    internal static class MenuAssets
    {
        public static GameObject CreatePrefab()
        {
            const string path = "Assets/Game/Prefabs/ConnectionMenu.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var root = new GameObject("ConnectionMenu", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(ConnectionMenu));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(900, 800);
            scaler.matchWidthOrHeight = 0.5f;
            var menu = root.GetComponent<ConnectionMenu>();

            var panel = Box("MenuPanel", root.transform, new Vector2(530, 440), Vector2.zero,
                new Color(0.055f, 0.08f, 0.13f));
            menu.MenuPanel = panel.gameObject;
            Label("Eyebrow", panel, "SPRINT 02   /   LOCAL MULTIPLAYER", 14,
                new Vector2(480, 35), new Vector2(0, 178), new Color(0.32f, 0.85f, 0.8f));
            Label("Title", panel, "Квадратный маршрут", 32,
                new Vector2(490, 60), new Vector2(0, 124), Color.white);
            Label("Subtitle", panel, "Одно поле. Каждый на своём пути.", 18,
                new Vector2(480, 40), new Vector2(0, 75), new Color(0.65f, 0.72f, 0.82f));
            menu.HostButton = Button("Host", panel, "Создать хост", new Vector2(0, 5),
                new Color(0.15f, 0.7f, 0.61f), new Vector2(410, 58));
            menu.ClientButton = Button("Client", panel, "Подключиться как клиент", new Vector2(0, -70),
                new Color(0.17f, 0.23f, 0.34f), new Vector2(410, 58));
            Label("Help", panel, "Два окна игры на одном компьютере\nСначала хост, затем клиент. Интернет не нужен.",
                16, new Vector2(480, 65), new Vector2(0, -155), new Color(0.65f, 0.72f, 0.82f));

            var status = Label("Status", root.transform, "Локальная игра • 127.0.0.1:7979", 17,
                new Vector2(850, 44), Vector2.zero, new Color(0.8f, 0.87f, 0.93f));
            status.rectTransform.anchorMin = status.rectTransform.anchorMax = new Vector2(0.5f, 1);
            status.rectTransform.anchoredPosition = new Vector2(0, -30);
            menu.StatusLabel = status;

            menu.LeaveButton = Button("Leave", root.transform, "В меню", Vector2.zero,
                new Color(0.14f, 0.19f, 0.28f), new Vector2(150, 42));
            var leaveRect = (RectTransform)menu.LeaveButton.transform;
            leaveRect.anchorMin = leaveRect.anchorMax = new Vector2(0.5f, 0);
            leaveRect.anchoredPosition = new Vector2(0, 32);
            menu.LeaveButton.gameObject.SetActive(false);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        internal static RectTransform Box(string name, Transform parent, Vector2 size, Vector2 position, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            obj.GetComponent<Image>().color = color;
            return rect;
        }

        internal static Text Label(string name, Transform parent, string value, int size,
            Vector2 bounds, Vector2 position, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var label = obj.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.rectTransform.sizeDelta = bounds;
            label.rectTransform.anchoredPosition = position;
            return label;
        }

        internal static Button Button(string name, Transform parent, string caption, Vector2 position,
            Color color, Vector2 size)
        {
            var rect = Box(name, parent, size, position, color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            Label("Text", rect, caption, 20, size, Vector2.zero, Color.white);
            return button;
        }
    }
}

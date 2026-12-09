using System.IO;
using Sprint2.Presentation.Menu;
using Sprint2.Presentation.Simulation;
using Sprint2.Presentation.Tutorial;
using Sprint2.Programming;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static class TutorialAssets
    {
        public const string PanelPath = "Assets/Game/Presentation/Tutorial/Prefabs/TutorialPanel.prefab";
        private const string ExamplesPath = "Assets/Game/Programming/Examples/";

        [MenuItem("Sprint2/Prepare Tutorial")]
        public static void Apply()
        {
            CreatePanel();
            UpdatePrefab(ProgrammingShellAssets.PrefabPath, ConfigureShell);
            UpdatePrefab(StartMenuPrefab.Path, root => ConfigureMenu(root.GetComponent<StartMenuView>()));
            AssetDatabase.SaveAssets();
            Debug.Log("Tutorial and two example programs are connected to the saved menus.");
        }

        internal static void ConfigureMenu(StartMenuView menu)
        {
            var existing = menu.MainPanel.transform.Find("Tutorial");
            menu.TutorialButton = existing != null ? existing.GetComponent<Button>()
                : StartMenuAssets.Button("Tutorial", menu.MainPanel.transform, "Обучение",
                    new Vector2(440, 44), new Vector2(0, -160), StartMenuAssets.Panel, StartMenuAssets.Ink);
            DisableNavigation(menu.TutorialButton);
        }

        internal static void ConfigureShell(GameObject root)
        {
            var controller = root.GetComponent<TutorialController>();
            if (controller == null) controller = root.AddComponent<TutorialController>();
            var panel = root.GetComponentInChildren<TutorialPanel>(true);
            if (panel == null)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath);
                if (asset == null) asset = CreatePanel();
                panel = ((GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform)).GetComponent<TutorialPanel>();
            }

            var header = root.transform.Find("Header");
            var help = header.Find("Help");
            var button = help != null ? help.GetComponent<Button>()
                : ProgrammingUiStyle.Button("Help", header, "Помощь", 12);
            Place((RectTransform)button.transform, new Vector2(0, 1), new Vector2(136, -17), new Vector2(96, 28));
            DisableNavigation(button);

            var highlight = root.transform.Find("TutorialHighlight") as RectTransform;
            if (highlight == null) highlight = CreateHighlight(root.transform, "TutorialHighlight");
            highlight.gameObject.SetActive(false);
            var baseHighlight = root.transform.Find("TutorialBaseHighlight") as RectTransform;
            if (baseHighlight == null) baseHighlight = CreateHighlight(root.transform, "TutorialBaseHighlight");
            baseHighlight.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
            controller.Menu = root.GetComponent<ProgrammingMenu>();
            controller.Editor = controller.Menu.Editor;
            controller.Content = (RectTransform)root.transform.Find("Content");
            controller.Panel = panel;
            controller.MatchControls = root.GetComponent<MatchControlsView>();
            controller.OpenButton = button;
            controller.Highlight = highlight;
            controller.BaseHighlight = baseHighlight;
            controller.ShooterExample = AssetDatabase.LoadAssetAtPath<TextAsset>(ExamplesPath + "Shooter.xml");
            controller.RouteExample = AssetDatabase.LoadAssetAtPath<TextAsset>(ExamplesPath + "ShortRoute.xml");
        }

        private static GameObject CreatePanel()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PanelPath));
            var root = ProgrammingUiStyle.Box("TutorialPanel", null, ProgrammingUiStyle.Panel).gameObject;
            var rect = (RectTransform)root.transform;
            rect.anchorMin = new Vector2(1, 0);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(1, 0.5f);
            rect.sizeDelta = new Vector2(330, -56);
            rect.anchoredPosition = new Vector2(0, -28);
            var panel = root.AddComponent<TutorialPanel>();
            panel.Progress = Label("Progress", rect, "Обучение", 11, ProgrammingUiStyle.Muted);
            panel.Title = Label("Title", rect, "Твоя цель", 20, ProgrammingUiStyle.Ink);
            panel.Status = Label("Status", rect, "Игра продолжается во время обучения.", 12, ProgrammingUiStyle.Muted);

            var scrollRoot = ProgrammingUiStyle.Box("BodyScroll", rect, Color.clear).rectTransform;
            panel.BodyScroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            var viewport = ProgrammingUiStyle.Box("Viewport", scrollRoot, Color.clear).rectTransform;
            ProgrammingUiStyle.Fill(viewport);
            viewport.offsetMax = new Vector2(-20, 0);
            viewport.gameObject.AddComponent<RectMask2D>();
            panel.Body = Label("Body", viewport, "", 15, ProgrammingUiStyle.Ink);
            panel.Body.supportRichText = false;
            panel.Body.verticalOverflow = VerticalWrapMode.Overflow;
            var body = panel.Body.rectTransform;
            body.anchorMin = new Vector2(0, 1);
            body.anchorMax = Vector2.one;
            body.pivot = new Vector2(0.5f, 1);
            body.offsetMin = body.offsetMax = Vector2.zero;
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            panel.BodyScroll.content = body;
            panel.BodyScroll.viewport = viewport;
            panel.BodyScroll.horizontal = false;
            panel.BodyScroll.movementType = ScrollRect.MovementType.Clamped;
            panel.BodyScroll.scrollSensitivity = 24;
            panel.BodyScroll.verticalScrollbar = CreateBodyScrollbar(scrollRoot);
            panel.BodyScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            panel.Back = ProgrammingUiStyle.Button("Back", rect, "Назад");
            panel.Next = ProgrammingUiStyle.Button("Next", rect, "Далее");
            panel.Close = ProgrammingUiStyle.Button("Close", rect, "×", 20);
            panel.Examples = ProgrammingUiStyle.Button("Examples", rect, "Примеры");
            panel.Practice = ProgrammingUiStyle.Button("Practice", rect, "Практика", 12);
            panel.Shooter = ProgrammingUiStyle.Button("Shooter", rect, "Добавить «Стрелок»", 12);
            panel.Route = ProgrammingUiStyle.Button("Route", rect, "Добавить «Обход»", 12);
            panel.Restart = ProgrammingUiStyle.Button("Restart", rect, "Сначала", 12);
            foreach (var button in root.GetComponentsInChildren<Button>()) DisableNavigation(button);
            panel.SetCompact(false);
            root.SetActive(false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PanelPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Scrollbar CreateBodyScrollbar(Transform parent)
        {
            var track = ProgrammingUiStyle.Box("Scrollbar", parent, ProgrammingUiStyle.Line);
            var rect = track.rectTransform;
            rect.anchorMin = Vector2.right;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(-14, 0);
            rect.offsetMax = Vector2.zero;
            var area = ProgrammingUiStyle.Rect("SlidingArea", rect);
            ProgrammingUiStyle.Fill(area);
            area.offsetMin = new Vector2(2, 2);
            area.offsetMax = new Vector2(-2, -2);
            var handle = ProgrammingUiStyle.Box("Handle", area, ProgrammingUiStyle.Accent);
            ProgrammingUiStyle.Fill(handle.rectTransform);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
            return scrollbar;
        }

        private static Text Label(string name, Transform parent, string text, int size, Color color)
        {
            var label = StartMenuAssets.Label(name, parent, text, size, Vector2.zero, Vector2.zero, color);
            label.alignment = TextAnchor.UpperLeft;
            label.supportRichText = false;
            return label;
        }

        private static RectTransform CreateHighlight(Transform parent, string name)
        {
            var root = ProgrammingUiStyle.Rect(name, parent);
            Edge(root, "Top", new Vector2(0, 1), Vector2.one, new Vector2(0, 3));
            Edge(root, "Bottom", Vector2.zero, new Vector2(1, 0), new Vector2(0, 3));
            Edge(root, "Left", Vector2.zero, new Vector2(0, 1), new Vector2(3, 0));
            Edge(root, "Right", new Vector2(1, 0), Vector2.one, new Vector2(3, 0));
            return root;
        }

        private static void Edge(Transform parent, string name, Vector2 min, Vector2 max, Vector2 size)
        {
            var edge = ProgrammingUiStyle.Box(name, parent, ProgrammingUiStyle.Accent);
            edge.raycastTarget = false;
            edge.rectTransform.anchorMin = min;
            edge.rectTransform.anchorMax = max;
            edge.rectTransform.sizeDelta = size;
            edge.rectTransform.anchoredPosition = Vector2.zero;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void DisableNavigation(Button button)
        {
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
        }

        private static void UpdatePrefab(string path, System.Action<GameObject> apply)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                apply(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}

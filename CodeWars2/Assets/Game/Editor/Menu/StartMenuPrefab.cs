using System.IO;
using Sprint2.Presentation.Menu;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.StartMenuAssets;

namespace Sprint2.Editor
{
    internal static class StartMenuPrefab
    {
        internal const string Path = "Assets/Game/Presentation/Menu/Prefabs/StartMenu.prefab";

        internal static GameObject Create()
        {
            StartMenuSprites.Create();
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            var root = new GameObject("StartMenu", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(StartMenuView));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1024, 704);
            scaler.matchWidthOrHeight = 0.5f;

            var click = root.AddComponent<AudioSource>();
            click.playOnAwake = false;
            click.volume = 0.3f;
            click.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Presentation/Audio/Clips/Click_014.wav");

            var background = Image("Background", root.transform, Vector2.zero, Vector2.zero, Background);
            Stretch(background.rectTransform);
            Decoration(root.transform, "LeftDecoration", new Vector2(0, 0.5f), new Vector2(-20, 87));
            Decoration(root.transform, "RightDecoration", new Vector2(1, 0.5f), new Vector2(-15, -157));

            var menu = root.GetComponent<StartMenuView>();
            Main(menu);
            Connection(menu);
            SoloModes(menu);
            menu.IdleColor = Panel;
            menu.SelectedColor = Color.Lerp(Panel, Selected, 0.1f);
            menu.IdleBorderColor = Line;
            menu.SelectedBorderColor = Selected;
            menu.SoloButton.image.color = menu.SelectedColor;
            menu.SoloBorder.color = Selected;
            menu.ConnectionPanel.SetActive(false);
            menu.SoloModePanel.SetActive(false);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void Main(StartMenuView menu)
        {
            var panel = Rect("MainPanel", menu.transform, new Vector2(440, 235), new Vector2(0, 56));
            menu.MainPanel = panel.gameObject;
            Label("Title", panel, "Paints", 64, new Vector2(440, 82), new Vector2(0, 76), Ink);

            menu.SoloButton = Button("Solo", panel, "Одиночный", new Vector2(216, 64),
                new Vector2(-112, -26), Panel, Ink);
            menu.MultiplayerButton = Button("Multiplayer", panel, "Мультиплеер", new Vector2(216, 64),
                new Vector2(112, -26), Panel, Ink);
            menu.SoloBorder = menu.SoloButton.GetComponent<Image>();
            menu.MultiplayerBorder = menu.MultiplayerButton.GetComponent<Image>();
            menu.PlayButton = Button("Play", panel, "Далее", new Vector2(440, 54),
                new Vector2(0, -97), Accent, AccentInk, false);
            menu.TutorialButton = Button("Tutorial", panel, "Обучение", new Vector2(440, 44),
                new Vector2(0, -160), Panel, Ink);

            menu.MusicDown = Button("MusicDown", panel, "−", new Vector2(40, 40),
                new Vector2(-200, -216), Panel, Ink);
            menu.MusicLevel = Label("MusicLevel", panel, "Музыка  100%", 15, new Vector2(132, 40),
                new Vector2(-112, -216), Ink);
            menu.MusicUp = Button("MusicUp", panel, "+", new Vector2(40, 40),
                new Vector2(-24, -216), Panel, Ink);
            menu.EffectsDown = Button("EffectsDown", panel, "−", new Vector2(40, 40),
                new Vector2(24, -216), Panel, Ink);
            menu.EffectsLevel = Label("EffectsLevel", panel, "Эффекты  100%", 15, new Vector2(132, 40),
                new Vector2(112, -216), Ink);
            menu.EffectsUp = Button("EffectsUp", panel, "+", new Vector2(40, 40),
                new Vector2(200, -216), Panel, Ink);
        }

        private static void Connection(StartMenuView menu)
        {
            var panel = Rect("ConnectionPanel", menu.transform, new Vector2(440, 460), Vector2.zero);
            menu.ConnectionPanel = panel.gameObject;
            Label("Title", panel, "Paints", 64, new Vector2(440, 82), new Vector2(0, 170), Ink);
            menu.HostButton = Button("Host", panel, "Зайти как хост", new Vector2(440, 54),
                new Vector2(0, 78), Accent, AccentInk, false);
            menu.JoinButton = Button("Join", panel, "Подключиться", new Vector2(440, 54),
                new Vector2(0, -89), Panel, Ink);
            menu.ConnectionStatus = Label("Status", panel, "", 13, new Vector2(340, 44),
                new Vector2(10, -148), Muted);

            var dot = Image("StatusDot", panel, new Vector2(7, 7), new Vector2(-180, -148),
                Selected, StartMenuSprites.Rounded);
            menu.StatusDot = dot.gameObject;
            menu.StatusDot.SetActive(false);

            menu.BackButton = Button("Back", panel, "Назад", new Vector2(140, 44),
                new Vector2(0, -204), Color.clear, Muted, false);
            menu.BackButton.GetComponent<Image>().color = Color.clear;
            menu.BackLabel = menu.BackButton.GetComponentInChildren<Text>();
            menu.BackLabel.fontSize = 13;
            StartMenuAddressField.Create(menu);
        }

        private static void SoloModes(StartMenuView menu)
        {
            var panel = Rect("SoloModePanel", menu.transform, new Vector2(500, 440), Vector2.zero);
            menu.SoloModePanel = panel.gameObject;
            Label("Title", panel, "Одиночная игра", 32, new Vector2(500, 60), new Vector2(0, 175), Ink);
            menu.SandboxModeButton = Button("Sandbox", panel, "Песочница", new Vector2(440, 54),
                new Vector2(0, 97), Panel, Ink);
            menu.StandardModeButton = Button("Standard", panel, "Обычный", new Vector2(440, 54),
                new Vector2(0, 31), Accent, AccentInk, false);
            menu.SoloModeDescription = Label("Description", panel,
                "Играй за синих против бота. Размещай роботов и назначай им программы.",
                15, new Vector2(440, 80), new Vector2(0, -47), Ink);
            menu.SoloPlayButton = Button("Start", panel, "Начать играть", new Vector2(440, 54),
                new Vector2(0, -121), Accent, AccentInk, false);
            menu.SoloBackButton = Button("Back", panel, "Назад", new Vector2(140, 44),
                new Vector2(0, -183), Color.clear, Muted, false);
        }

        private static void Decoration(Transform parent, string name, Vector2 anchor, Vector2 position)
        {
            var decoration = Image(name, parent, new Vector2(336, 336), position, Line,
                StartMenuSprites.Decoration);
            decoration.type = UnityEngine.UI.Image.Type.Simple;
            decoration.rectTransform.anchorMin = anchor;
            decoration.rectTransform.anchorMax = anchor;
            decoration.rectTransform.localRotation = Quaternion.Euler(0, 0, 27);
        }
    }
}

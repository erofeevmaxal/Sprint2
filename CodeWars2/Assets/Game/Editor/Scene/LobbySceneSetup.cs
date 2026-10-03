using System;
using System.IO;
using System.Linq;
using Sprint2.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static class LobbySceneSetup
    {
        [MenuItem("Sprint2/Create Lobby Scene")]
        public static void Create()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            if (File.Exists(ConnectionMenu.LobbyScenePath))
                throw new InvalidOperationException("Lobby already exists; edit its scene/prefab instead.");
            var previous = SceneManager.GetActiveScene();
            if (previous.isDirty) throw new InvalidOperationException("Save the active scene first.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var root = new GameObject("LobbyMenu", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(LobbyMenu));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(900, 800);
            scaler.matchWidthOrHeight = 0.5f;

            var background = MenuAssets.Box("Background", root.transform, Vector2.zero, Vector2.zero,
                new Color(0.025f, 0.04f, 0.065f));
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
            var panel = MenuAssets.Box("Panel", root.transform, new Vector2(620, 670), Vector2.zero,
                new Color(0.055f, 0.08f, 0.13f));
            var menu = root.GetComponent<LobbyMenu>();
            var muted = new Color(0.65f, 0.72f, 0.82f);
            menu.Title = MenuAssets.Label("Title", panel, "Лобби", 34, new Vector2(560, 55), new Vector2(0, 274), Color.white);
            MenuAssets.Label("ModeLabel", panel, "РЕЖИМ ИГРЫ • ВЫБИРАЕТ ХОСТ", 14,
                new Vector2(560, 30), new Vector2(0, 220), muted);
            menu.ModeButton = MenuAssets.Button("Mode", panel, "Захват флага", new Vector2(0, 173),
                new Color(0.17f, 0.23f, 0.34f), new Vector2(500, 56));
            menu.Players = MenuAssets.Label("Players", panel, "Ожидание игроков…", 22,
                new Vector2(540, 120), new Vector2(0, 63), Color.white);
            menu.Description = MenuAssets.Label("Description", panel, "", 17,
                new Vector2(550, 85), new Vector2(0, -50), muted);
            menu.ReadyButton = MenuAssets.Button("Ready", panel, "Готов", new Vector2(0, -136),
                new Color(0.15f, 0.7f, 0.61f), new Vector2(500, 56));
            menu.ReadyCaption = menu.ReadyButton.GetComponentInChildren<Text>();
            menu.StartButton = MenuAssets.Button("Start", panel, "Начать матч", new Vector2(0, -204),
                new Color(0.17f, 0.23f, 0.34f), new Vector2(500, 56));
            menu.LeaveButton = MenuAssets.Button("Leave", panel, "В главное меню", new Vector2(0, -275),
                new Color(0.1f, 0.14f, 0.21f), new Vector2(300, 44));

            const string prefabPath = "Assets/Game/Prefabs/LobbyMenu.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            PrefabUtility.InstantiatePrefab(prefab, scene);
            EditorSceneManager.SaveScene(scene, ConnectionMenu.LobbyScenePath);
            EditorSceneManager.CloseScene(scene, true);
            SceneManager.SetActiveScene(previous);
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(item => item.path == ConnectionMenu.LobbyScenePath))
                scenes.Add(new EditorBuildSettingsScene(ConnectionMenu.LobbyScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }
    }
}

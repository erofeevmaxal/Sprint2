using System.IO;
using Sprint2.Board;
using Sprint2.UI;
using Unity.Scenes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace Sprint2.Editor
{
    public static class GameSceneSetup
    {
        [MenuItem("Sprint2/Create Game Scene")]
        public static void Create()
        {
            if (File.Exists(WindowsBuild.ScenePath))
                throw new System.InvalidOperationException("Main scene already exists; edit the saved scene instead.");
            if (SceneManager.GetActiveScene().isDirty)
                throw new System.InvalidOperationException("Save the active scene before creating the game scene.");

            foreach (string folder in new[] { "Scenes", "Prefabs", "Materials" })
                Directory.CreateDirectory($"{BoardAssets.Root}/{folder}");
            AssetDatabase.Refresh();

            var main = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var tileMaterial = BoardAssets.Material("Tile", new Color(0.15f, 0.23f, 0.30f));
            var alternate = BoardAssets.Material("TileAlternate", new Color(0.19f, 0.29f, 0.35f));
            var playerMaterial = BoardAssets.Material("Player", Color.white);
            var tile = BoardAssets.CubePrefab("Tile", new Vector3(1, 0.12f, 1), tileMaterial);
            var player = BoardAssets.CubePrefab("PlayerSquare", new Vector3(0.65f, 0.28f, 0.65f), playerMaterial, true);

            EditorSceneManager.SaveScene(main, WindowsBuild.ScenePath);

            var data = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(data);
            var board = new GameObject("Board").AddComponent<BoardAuthoring>();
            board.PlayerPrefab = player;

            float offset = (BoardLayout.Width - 1) * board.TileStep * 0.5f;
            for (int z = 0; z < BoardLayout.Width; z++)
            for (int x = 0; x < BoardLayout.Width; x++)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(tile, data);
                instance.name = $"Tile_{x:00}_{z:00}";
                instance.transform.SetParent(board.transform);
                instance.transform.position = new Vector3(x * board.TileStep - offset, 0, z * board.TileStep - offset);
                if ((x / 3 + z / 3) % 2 == 1)
                    instance.GetComponent<MeshRenderer>().sharedMaterial = alternate;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.GetComponent<MeshRenderer>());
            }

            const string dataPath = "Assets/Game/Scenes/Board.unity";
            EditorSceneManager.SaveScene(data, dataPath);
            EditorSceneManager.CloseScene(data, true);
            SceneManager.SetActiveScene(main);
            var subScene = new GameObject("Board SubScene").AddComponent<SubScene>();
            subScene.AutoLoadScene = false;
            subScene.SceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(dataPath);

            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 18, 0);
            camera.transform.rotation = Quaternion.Euler(90, 0, 0);
            camera.orthographic = true;
            camera.orthographicSize = 8.1f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.04f, 0.065f);

            var ui = (GameObject)PrefabUtility.InstantiatePrefab(MenuAssets.CreatePrefab(), main);
            ui.GetComponent<ConnectionMenu>().GameData = subScene;
            PrefabUtility.RecordPrefabInstancePropertyModifications(ui.GetComponent<ConnectionMenu>());
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            PlayerSettings.productName = "Sprint2";
            PlayerSettings.companyName = "Sprint2";
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 900;
            PlayerSettings.defaultScreenHeight = 800;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowUnsafeCode = true;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(WindowsBuild.ScenePath, true) };
            EditorSceneManager.SaveScene(main, WindowsBuild.ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Saved Main scene, Board SubScene, 144 prefab tiles, player and menu prefabs.");
        }
    }
}

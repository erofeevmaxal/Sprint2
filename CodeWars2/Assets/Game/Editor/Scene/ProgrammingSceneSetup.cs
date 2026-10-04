using Gree.UnityWebView;
using Sprint2.Board;
using Sprint2.Programming;
using Sprint2.Units;
using Unity.NetCode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    public static class ProgrammingSceneSetup
    {
        [MenuItem("Sprint2/Setup Programming")]
        public static void Create()
        {
            var cube = CreatePrefab("ProgrammableCube", false);
            var flag = CreatePrefab("TeamFlag", true);
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/Board.unity", OpenSceneMode.Additive);
            var board = Object.FindFirstObjectByType<BoardAuthoring>();
            ResizeBoard(board);
            var existing = GameObject.Find("UnitSpawnPoints");
            if (existing != null) Object.DestroyImmediate(existing);
            var root = new GameObject("UnitSpawnPoints");
            SceneManager.MoveGameObjectToScene(root, scene);
            int[,] cells = { { 0, 0 }, { 0, 2 }, { 2, 0 }, { 2, 2 }, { 5, 5 }, { 5, 3 }, { 3, 5 }, { 3, 3 } };
            for (int i = 0; i < 8; i++)
            {
                bool isFlag = i % 4 == 3;
                var point = new GameObject(isFlag ? $"Flag_{i / 4}" : $"Cube_{i / 4}_{i % 4}").AddComponent<SpawnPointAuthoring>();
                point.transform.SetParent(root.transform);
                point.Prefab = isFlag ? flag : cube;
                point.Slot = i / 4;
                point.Index = isFlag ? -1 : i % 4;
                float offset = (BoardLayout.Width - 1) * 0.5f;
                point.transform.position = new Vector3((cells[i, 0] - offset) * board.TileStep,
                    isFlag ? 0.5f : 0.4f, (cells[i, 1] - offset) * board.TileStep);
                point.transform.rotation = Quaternion.Euler(0, i < 4 ? 0 : 180, 0);
            }
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.CloseScene(scene, true);
            SceneManager.SetActiveScene(previous);

            const string path = "Assets/Game/Prefabs/LobbyMenu.prefab";
            var menu = PrefabUtility.LoadPrefabContents(path);
            var editor = menu.GetComponent<ProgrammingMenu>();
            if (editor == null) editor = menu.AddComponent<ProgrammingMenu>();
            if (menu.GetComponent<MatchViewLayout>() == null) menu.AddComponent<MatchViewLayout>();
            var webView = menu.GetComponent<WebViewObject>();
            if (webView == null) webView = menu.AddComponent<WebViewObject>();
            editor.WebView = webView;
            editor.LobbyPanel = menu.transform.Find("Panel").gameObject;
            editor.LobbyBackground = menu.transform.Find("Background").gameObject;
            var oldHud = menu.transform.Find("MatchHud");
            if (oldHud != null) Object.DestroyImmediate(oldHud.gameObject);
            var hud = MenuAssets.Box("MatchHud", menu.transform, Vector2.zero, Vector2.zero, new Color(0.055f, 0.08f, 0.13f));
            hud.anchorMin = new Vector2(1 - MatchViewLayout.SidebarWidth, 0);
            hud.anchorMax = Vector2.one;
            hud.offsetMin = hud.offsetMax = Vector2.zero;
            editor.Hud = hud.gameObject;
            editor.Status = MenuAssets.Label("Status", hud, "", 17, Vector2.zero, Vector2.zero, Color.white);
            Stretch(editor.Status.rectTransform, 0.55f, 0.96f);
            editor.ActionButton = MenuAssets.Button("Action", hud, "Готов / запуск", Vector2.zero,
                new Color(0.15f, 0.7f, 0.61f), new Vector2(150, 60));
            Stretch((RectTransform)editor.ActionButton.transform, 0.40f, 0.50f);
            editor.ActionCaption = editor.ActionButton.GetComponentInChildren<Text>();
            editor.EditorButton = MenuAssets.Button("Editor", hud, "Скрыть редактор", Vector2.zero,
                new Color(0.17f, 0.23f, 0.34f), new Vector2(150, 60));
            editor.EditorCaption = editor.EditorButton.GetComponentInChildren<Text>();
            Stretch((RectTransform)editor.EditorButton.transform, 0.27f, 0.37f);
            editor.LeaveButton = MenuAssets.Button("Exit", hud, "В меню", Vector2.zero,
                new Color(0.17f, 0.23f, 0.34f), new Vector2(120, 48));
            Stretch((RectTransform)editor.LeaveButton.transform, 0.04f, 0.12f);
            foreach (var button in new[] { editor.ActionButton, editor.EditorButton, editor.LeaveButton })
            {
                var caption = button.GetComponentInChildren<Text>();
                caption.fontSize = 17;
                Stretch(caption.rectTransform, 0, 1);
            }
            PrefabUtility.SaveAsPrefabAsset(menu, path);
            PrefabUtility.UnloadPrefabContents(menu);
            AssetDatabase.SaveAssets();
            Debug.Log("Programming scene, HUD, ghost prefabs and eight spawn points saved.");
        }

        private static void Stretch(RectTransform rect, float bottom, float top)
        {
            rect.anchorMin = new Vector2(0, bottom);
            rect.anchorMax = new Vector2(1, top);
            rect.offsetMin = new Vector2(8, 0);
            rect.offsetMax = new Vector2(-8, 0);
        }

        private static void ResizeBoard(BoardAuthoring board)
        {
            for (int i = board.transform.childCount - 1; i >= 0; i--)
            {
                var tile = board.transform.GetChild(i);
                if (!tile.name.StartsWith("Tile_")) continue;
                string[] cell = tile.name.Split('_');
                int x = int.Parse(cell[1]);
                int z = int.Parse(cell[2]);
                if (x >= BoardLayout.Width || z >= BoardLayout.Width)
                {
                    Object.DestroyImmediate(tile.gameObject);
                    continue;
                }
                float offset = (BoardLayout.Width - 1) * board.TileStep * 0.5f;
                tile.position = new Vector3(x * board.TileStep - offset, 0, z * board.TileStep - offset);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tile);
            }
        }

        private static GameObject CreatePrefab(string name, bool flag)
        {
            string path = $"Assets/Game/Prefabs/{name}.prefab";
            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = name;
            root.transform.localScale = flag ? new Vector3(0.25f, 0.85f, 0.25f) : new Vector3(0.65f, 0.65f, 0.65f);
            Object.DestroyImmediate(root.GetComponent<Collider>());
            root.GetComponent<MeshRenderer>().sharedMaterial = BoardAssets.Material("Player", Color.white);
            root.AddComponent<UnitAuthoring>().IsFlag = flag;
            var ghost = root.AddComponent<GhostAuthoringComponent>();
            ghost.HasOwner = true;
            ghost.DefaultGhostMode = GhostMode.Interpolated;
            ghost.SupportedGhostModes = GhostModeMask.Interpolated;

            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = flag ? "Banner" : "ForwardMarker";
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.SetParent(root.transform, false);
            marker.transform.localScale = flag ? new Vector3(2.2f, 0.35f, 0.4f) : new Vector3(0.5f, 0.03f, 0.22f);
            marker.transform.localPosition = flag ? new Vector3(0.8f, 0.28f, 0) : new Vector3(0, 0.52f, 0.27f);
            marker.GetComponent<MeshRenderer>().sharedMaterial = BoardAssets.Material("UnitMarker", Color.white);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}

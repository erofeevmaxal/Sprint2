using System.IO;
using Sprint2.Programming;
using Sprint2.Presentation.Results;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    internal static class RoundResultsAssets
    {
        internal const string TilePath = "Assets/Game/Presentation/Results/Prefabs/ResultTile.prefab";
        internal const string ResultsPath = "Assets/Game/Presentation/Results/Prefabs/RoundResults.prefab";

        internal static void Apply(int capacity)
        {
            var tile = PrepareTile();
            var resultRoot = Rect("RoundResults", null).gameObject;
            Fill((RectTransform)resultRoot.transform);
            try
            {
                var view = resultRoot.AddComponent<RoundResultsView>();
                var background = Box("Content", resultRoot.transform, new Color(0.035f, 0.055f, 0.07f, 0.94f));
                background.gameObject.AddComponent<RectMask2D>();
                Fill(background.rectTransform);
                background.rectTransform.offsetMin = new Vector2(12, 12);
                background.rectTransform.offsetMax = new Vector2(-12, -12);
                view.Panel = background.gameObject;
                view.Heading = Label(background.transform, "Heading", "ИТОГИ РАУНДА", 26, Ink, 0.86f, 0.96f);
                Label(background.transform, "Subtitle", "ТЕРРИТОРИЯ КОМАНД", 13, Muted, 0.80f, 0.85f);
                view.BlueCount = Team(background.transform, false);
                view.RedCount = Team(background.transform, true);

                view.PileArea = Rect("Piles", background.transform);
                view.PileArea.anchorMin = new Vector2(0.04f, 0.16f);
                view.PileArea.anchorMax = new Vector2(0.96f, 0.64f);
                view.PileArea.offsetMin = view.PileArea.offsetMax = Vector2.zero;
                view.Tiles = new Image[capacity];
                for (int i = 0; i < capacity; i++)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(tile, view.PileArea);
                    instance.name = $"Tile-{i}";
                    instance.SetActive(false);
                    view.Tiles[i] = instance.GetComponent<Image>();
                }

                view.Detail = Label(background.transform, "Detail", "1 клетка = 1 очко", 14, Muted, 0.09f, 0.15f);
                view.SkipButton = Button("Skip", background.transform, "Показать результат сразу", 14);
                var buttonRect = (RectTransform)view.SkipButton.transform;
                buttonRect.anchorMin = new Vector2(0.25f, 0.025f);
                buttonRect.anchorMax = new Vector2(0.75f, 0.08f);
                buttonRect.offsetMin = buttonRect.offsetMax = Vector2.zero;
                view.Panel.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(resultRoot, ResultsPath);
            }
            finally { Object.DestroyImmediate(resultRoot); }

            var root = PrefabUtility.LoadPrefabContents(ProgrammingShellAssets.PrefabPath);
            try
            {
                var oldView = root.GetComponent<RoundResultsView>();
                if (oldView != null) Object.DestroyImmediate(oldView);
                var parent = root.GetComponent<MatchViewLayout>().SimulationPanel;
                var previous = parent.Find("RoundResults");
                if (previous != null) Object.DestroyImmediate(previous.gameObject);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(ResultsPath), parent);
                Fill((RectTransform)instance.transform);
                var view = instance.GetComponent<RoundResultsView>();
                view.ArenaImage = parent.GetComponentInChildren<RawImage>(true);
                PrefabUtility.RecordPrefabInstancePropertyModifications(view);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                PrefabUtility.SaveAsPrefabAsset(root, ProgrammingShellAssets.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static GameObject PrepareTile()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TilePath));
            AssetDatabase.Refresh();
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(TilePath);
            if (saved != null) return saved;
            var root = new GameObject("ResultTile", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Shadow));
            try
            {
                var image = root.GetComponent<Image>();
                image.raycastTarget = false;
                var shadow = root.GetComponent<Shadow>();
                shadow.effectDistance = new Vector2(1, -2);
                shadow.effectColor = new Color(0, 0, 0, 0.5f);
                return PrefabUtility.SaveAsPrefabAsset(root, TilePath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Text Team(Transform parent, bool red)
        {
            Color color = red ? Hex("ff6370") : Hex("58b7ff");
            float left = red ? 0.52f : 0.04f;
            var name = Label(parent, red ? "RedTeam" : "BlueTeam", red ? "КРАСНЫЕ" : "СИНИЕ", 16, color, 0.72f, 0.77f);
            name.rectTransform.anchorMin = new Vector2(left, 0.72f);
            name.rectTransform.anchorMax = new Vector2(left + 0.44f, 0.77f);
            var count = Label(parent, red ? "RedCount" : "BlueCount", "0", 46, color, 0.62f, 0.72f);
            count.rectTransform.anchorMin = new Vector2(left, 0.62f);
            count.rectTransform.anchorMax = new Vector2(left + 0.44f, 0.72f);
            return count;
        }

        private static Text Label(Transform parent, string name, string text, int size, Color color, float bottom, float top)
        {
            var label = MenuAssets.Label(name, parent, text, size, Vector2.zero, Vector2.zero, color);
            label.rectTransform.anchorMin = new Vector2(0.03f, bottom);
            label.rectTransform.anchorMax = new Vector2(0.97f, top);
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = size;
            return label;
        }
    }
}

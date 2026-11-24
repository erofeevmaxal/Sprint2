using Sprint2.Programming;
using Sprint2.Presentation.Results;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    public static class RoundResultsAssets
    {
        internal const string ResultsPath = "Assets/Game/Presentation/Results/Prefabs/RoundResults.prefab";

        public static void Apply()
        {
            var resultRoot = Rect("RoundResults", null).gameObject;
            Fill((RectTransform)resultRoot.transform);
            try
            {
                var view = resultRoot.AddComponent<RoundResultsView>();
                var background = Box("Content", resultRoot.transform, new Color(0.035f, 0.055f, 0.07f, 0.94f));
                background.gameObject.AddComponent<RectMask2D>();
                Fill(background.rectTransform);
                view.Panel = background.gameObject;
                var plate = Box("Scoreboard", background.transform, Hex("18233b"));
                Anchors(plate.rectTransform, 0.18f, 0.13f, 0.82f, 0.87f);
                plate.sprite = Rounded;
                plate.type = Image.Type.Sliced;
                var face = plate.transform;

                view.Accent = Box("TeamStripe", face, Hex("69caff"));
                Anchors(view.Accent.rectTransform, 0.14f, 0.965f, 0.86f, 0.975f);
                view.Emblem = Box("Robot", face, Color.white);
                view.Emblem.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/RobotBodies/Big.png");
                view.Emblem.preserveAspect = true;
                Anchors(view.Emblem.rectTransform, 0.33f, 0.63f, 0.67f, 0.9f);
                view.Heading = Label(face, "Heading", "ИТОГИ РАУНДА", 42, Ink, 0.48f, 0.64f);
                view.Heading.fontStyle = FontStyle.Bold;
                view.Detail = Label(face, "Detail", "", 18, Hex("bbc7df"), 0.39f, 0.48f);
                view.BlueCount = Team(face, false);
                view.RedCount = Team(face, true);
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
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                PrefabUtility.SaveAsPrefabAsset(root, ProgrammingShellAssets.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void Anchors(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Text Team(Transform parent, bool red)
        {
            float left = red ? 0.52f : 0.07f;
            var color = red ? Hex("ff8691") : Hex("68caff");
            var panel = Box(red ? "RedTeam" : "BlueTeam", parent, red ? Hex("39293d") : Hex("213a54"));
            Anchors(panel.rectTransform, left, 0.07f, left + 0.41f, 0.34f);
            panel.sprite = Rounded;
            panel.type = Image.Type.Sliced;
            Label(panel.transform, "Team", red ? "КРАСНЫЕ" : "СИНИЕ", 15, color, 0.62f, 0.92f);
            var count = Label(panel.transform, "Cells", "0", 38, color, 0.08f, 0.64f);
            count.fontStyle = FontStyle.Bold;
            return count;
        }

        private static Text Label(Transform parent, string name, string text, int size, Color color, float bottom, float top)
        {
            var label = MenuAssets.Label(name, parent, text, size, Vector2.zero, Vector2.zero, color);
            label.rectTransform.anchorMin = new Vector2(0.03f, bottom);
            label.rectTransform.anchorMax = new Vector2(0.97f, top);
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.alignment = TextAnchor.MiddleCenter;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = size;
            return label;
        }
    }
}

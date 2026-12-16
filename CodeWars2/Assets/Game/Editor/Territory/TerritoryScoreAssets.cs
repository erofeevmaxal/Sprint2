using System.IO;
using Sprint2.Presentation.Results;
using Sprint2.Programming;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sprint2.Editor.ProgrammingUiStyle;

namespace Sprint2.Editor
{
    public static class TerritoryScoreAssets
    {
        public const string PrefabPath = "Assets/Game/Presentation/Results/Prefabs/TerritoryScore.prefab";

        public static void Apply(GameObject shell)
        {
            var panel = shell.GetComponent<MatchViewLayout>().SimulationPanel;
            var previous = panel.Find("TerritoryScore");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var prefab = CreatePrefab();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, panel);
            var results = panel.Find("RoundResults");
            if (results != null) instance.transform.SetSiblingIndex(results.GetSiblingIndex());

            var viewport = (RectTransform)panel.Find("ArenaViewport");
            Fill(viewport);
            var image = (RectTransform)viewport.Find("ArenaImage");
            var fitter = image.GetComponent<AspectRatioFitter>();
            if (fitter != null) Object.DestroyImmediate(fitter);
            Fill(image);
        }

        private static GameObject CreatePrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var root = Rect("TerritoryScore", null);
            try
            {
                root.anchorMin = root.anchorMax = new Vector2(0.5f, 1);
                root.pivot = new Vector2(0.5f, 1);
                root.anchoredPosition = new Vector2(0, -10);
                root.sizeDelta = new Vector2(600, 56);
                var view = root.gameObject.AddComponent<TerritoryScoreView>();
                Color blue = Hex("3db5ff");
                Color red = Hex("ff596b");
                var border = RoundedBox("BarFrame", root, Hex("c8d4e6"));
                Stretch(border.rectTransform, 57, 0, -57, -24);
                var track = Box("Track", border.transform, Hex("343a4b"));
                Inset(track.rectTransform, 3);
                track.raycastTarget = false;
                var left = Box("Blue", track.transform, blue);
                Fill(left.rectTransform);
                left.rectTransform.anchorMax = new Vector2(0.5f, 1);
                left.raycastTarget = false;
                view.BlueFill = left.rectTransform;
                var right = Box("Red", track.transform, red);
                Fill(right.rectTransform);
                right.rectTransform.anchorMin = new Vector2(0.5f, 0);
                right.raycastTarget = false;
                view.RedFill = right.rectTransform;

                var shine = Box("Highlight", track.transform, new Color(1, 1, 1, 0.16f));
                Fill(shine.rectTransform);
                shine.rectTransform.anchorMin = new Vector2(0, 0.58f);
                shine.raycastTarget = false;
                view.BlueChange = ChangeBand(track.transform, "BlueChange");
                view.RedChange = ChangeBand(track.transform, "RedChange");

                view.Timer = Label("Time", root, "2:00", 20, TextAnchor.MiddleCenter);
                Stretch(view.Timer.rectTransform, 0, -25, 0, -52);
                return PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        private static RectTransform ChangeBand(Transform parent, string name)
        {
            var band = Box(name, parent, Color.white);
            band.raycastTarget = false;
            Fill(band.rectTransform);
            band.rectTransform.anchorMin = new Vector2(0.5f, 0);
            band.rectTransform.anchorMax = new Vector2(0.5f, 1);
            return band.rectTransform;
        }

        private static Image RoundedBox(string name, Transform parent, Color color)
        {
            var image = Box(name, parent, color);
            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(string name, Transform parent, string caption, int size, TextAnchor alignment)
        {
            var text = MenuAssets.Label(name, parent, caption, size, Vector2.zero, Vector2.zero, Color.white);
            text.alignment = alignment;
            text.fontStyle = FontStyle.Bold;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        private static void Inset(RectTransform rect, float amount)
        {
            Fill(rect);
            rect.offsetMin = Vector2.one * amount;
            rect.offsetMax = Vector2.one * -amount;
        }
    }
}

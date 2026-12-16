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
                root.sizeDelta = new Vector2(600, 92);
                var view = root.gameObject.AddComponent<TerritoryScoreView>();
                Color blue = Hex("3db5ff");
                Color red = Hex("ff596b");
                var back = RoundedBox("Backdrop", root, Hex("0b1021"));
                Stretch(back.rectTransform, 0, 0, 0, -66);

                var border = RoundedBox("BarFrame", root, Hex("c8d4e6"));
                Stretch(border.rectTransform, 57, -31, -57, -55);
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

                view.BlueLabel = Label("BlueLabel", root, "СИНИЕ  50%", 14, TextAnchor.MiddleLeft);
                Stretch(view.BlueLabel.rectTransform, 70, -6, -70, -29);
                view.RedLabel = Label("RedLabel", root, "50%  КРАСНЫЕ", 14, TextAnchor.MiddleRight);
                Stretch(view.RedLabel.rectTransform, 70, -6, -70, -29);
                var timer = RoundedBox("Clock", root, Hex("080c18"));
                timer.rectTransform.anchorMin = timer.rectTransform.anchorMax = new Vector2(0.5f, 1);
                timer.rectTransform.sizeDelta = new Vector2(78, 27);
                timer.rectTransform.anchoredPosition = new Vector2(0, -77);
                view.Timer = Label("Time", timer.transform, "2:00", 20, TextAnchor.MiddleCenter);
                Fill(view.Timer.rectTransform);

                Portrait(root, false, blue);
                Portrait(root, true, red);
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

        private static void Portrait(Transform parent, bool red, Color color)
        {
            var frame = RoundedBox(red ? "RedPortrait" : "BluePortrait", parent, color);
            frame.gameObject.SetActive(false);
            var rect = frame.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(red ? 1 : 0, 1);
            rect.pivot = new Vector2(red ? 1 : 0, 1);
            rect.anchoredPosition = new Vector2(red ? -4 : 4, -4);
            rect.sizeDelta = new Vector2(60, 60);
            var face = RoundedBox("Face", frame.transform, Hex("152339"));
            Inset(face.rectTransform, 3);
            var icon = Box("Robot", face.transform, Color.white);
            Inset(icon.rectTransform, 3);
            icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/RobotBodies/Common.png");
            if (red) icon.color = new Color(1, 0.52f, 0.54f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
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

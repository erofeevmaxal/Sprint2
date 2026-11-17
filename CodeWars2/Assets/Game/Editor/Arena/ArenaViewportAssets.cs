using Sprint2.Presentation.Paint;
using Sprint2.Presentation.Simulation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    internal static class ArenaViewportAssets
    {
        internal const string TexturePath = "Assets/Game/Arena/Assets/ArenaView.renderTexture";

        internal static void Create(Transform panel)
        {
            var viewport = ProgrammingUiStyle.Rect("ArenaViewport", panel);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(12, 12);
            viewport.offsetMax = new Vector2(-12, -12);

            var image = new GameObject("ArenaImage", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(RawImage), typeof(AspectRatioFitter));
            image.transform.SetParent(viewport, false);
            var texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(TexturePath);
            var rawImage = image.GetComponent<RawImage>();
            rawImage.texture = texture;
            ConfigureNavigation(rawImage);

            var aspect = image.GetComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = (float)texture.width / texture.height;
        }

        internal static void ConfigureNavigation(RawImage image)
        {
            image.raycastTarget = true;
            if (image.GetComponent<ArenaViewportNavigation>() == null)
                image.gameObject.AddComponent<ArenaViewportNavigation>();
            if (image.GetComponent<RobotPaintHover>() == null)
                CreatePaintBadge(image);
            MapSelectionAssets.Configure(image.transform);
            ProgramRequestAssets.Configure(image.transform);
            WallPaintBarsAssets.Configure(image);
        }

        private static void CreatePaintBadge(RawImage viewport)
        {
            var view = viewport.gameObject.AddComponent<RobotPaintHover>();
            var badge = ProgrammingUiStyle.Box("RobotPaintBadge", viewport.transform, new Color(0.08f, 0.13f, 0.19f, 0.96f));
            badge.sprite = ProgrammingUiStyle.Rounded;
            badge.type = Image.Type.Sliced;
            badge.raycastTarget = false;

            view.Badge = badge.rectTransform;
            view.Badge.anchorMin = view.Badge.anchorMax = Vector2.zero;
            view.Badge.pivot = new Vector2(0.5f, 0);
            view.Badge.sizeDelta = new Vector2(118, 28);
            view.Label = MenuAssets.Label("Label", view.Badge, "", 14,
                Vector2.zero, Vector2.zero, new Color(0.84f, 0.92f, 1f));
            ProgrammingUiStyle.Fill(view.Label.rectTransform);
            view.Label.alignment = TextAnchor.MiddleCenter;
            badge.gameObject.SetActive(false);
        }
    }
}

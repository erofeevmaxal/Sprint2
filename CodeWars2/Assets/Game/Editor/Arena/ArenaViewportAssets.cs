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
        }
    }
}

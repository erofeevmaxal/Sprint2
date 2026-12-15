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
            ProgrammingUiStyle.Fill(viewport);

            var image = new GameObject("ArenaImage", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(RawImage));
            image.transform.SetParent(viewport, false);
            var texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(TexturePath);
            var rawImage = image.GetComponent<RawImage>();
            rawImage.texture = texture;
            ConfigureNavigation(rawImage);

            ProgrammingUiStyle.Fill(rawImage.rectTransform);
        }

        internal static void ConfigureNavigation(RawImage image)
        {
            image.raycastTarget = true;
            if (image.GetComponent<ArenaViewportNavigation>() == null)
                image.gameObject.AddComponent<ArenaViewportNavigation>();
            WallPaintBarsAssets.Configure(image);
        }
    }
}

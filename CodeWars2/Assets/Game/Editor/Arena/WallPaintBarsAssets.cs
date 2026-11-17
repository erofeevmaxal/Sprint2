using Sprint2.Presentation.Paint;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Editor
{
    internal static class WallPaintBarsAssets
    {
        internal static void Configure(RawImage viewport)
        {
            var existing = viewport.GetComponent<WallPaintBarsView>();
            if (existing != null)
            {
                if (existing.Graphic.GetComponent<CanvasRenderer>() == null)
                    existing.Graphic.gameObject.AddComponent<CanvasRenderer>();
                return;
            }

            var layer = ProgrammingUiStyle.Rect("WallPaintBars", viewport.transform);
            ProgrammingUiStyle.Fill(layer);
            layer.gameObject.AddComponent<RectMask2D>();
            layer.gameObject.AddComponent<CanvasRenderer>();
            var graphic = layer.gameObject.AddComponent<WallPaintBarsGraphic>();
            graphic.raycastTarget = false;

            var view = viewport.gameObject.AddComponent<WallPaintBarsView>();
            view.Graphic = graphic;
        }
    }
}

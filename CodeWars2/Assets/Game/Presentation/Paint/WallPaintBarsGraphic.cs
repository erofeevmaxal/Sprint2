using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Paint
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WallPaintBarsGraphic : MaskableGraphic
    {
        public Vector2 BarSize = new Vector2(72, 8);
        public Color BlueColor = new Color(0.2f, 0.55f, 1);
        public Color RedColor = new Color(1, 0.3f, 0.35f);
        public Color EmptyColor = new Color(0.18f, 0.21f, 0.25f);
        public Color BorderColor = new Color(0.03f, 0.05f, 0.08f);

        internal IEnumerable<WallPaintBarState> Bars;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (Bars == null) return;

            foreach (var bar in Bars)
            {
                if (!bar.OnScreen || bar.Alpha <= 0) continue;

                var rect = new Rect(bar.Anchor - new Vector2(BarSize.x * 0.5f, 0), BarSize);
                AddQuad(mesh, Rect.MinMaxRect(rect.xMin - 1, rect.yMin - 1,
                    rect.xMax + 1, rect.yMax + 1), BorderColor, bar.Alpha);
                AddQuad(mesh, rect, EmptyColor, bar.Alpha);

                float blue = bar.Capacity > 0 ? Mathf.Clamp01((float)bar.Blue / bar.Capacity) : 0;
                float red = bar.Capacity > 0 ? Mathf.Clamp01((float)bar.Red / bar.Capacity) : 0;
                AddQuad(mesh, new Rect(rect.xMin, rect.yMin, rect.width * blue, rect.height), BlueColor, bar.Alpha);
                AddQuad(mesh, new Rect(rect.xMax - rect.width * red, rect.yMin,
                    rect.width * red, rect.height), RedColor, bar.Alpha);
            }
        }

        private static void AddQuad(VertexHelper mesh, Rect rect, Color tint, float alpha)
        {
            if (rect.width <= 0) return;
            tint.a *= alpha;
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(rect.xMin, rect.yMin, 0), tint, Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMin, rect.yMax, 0), tint, Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMax, 0), tint, Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMin, 0), tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}

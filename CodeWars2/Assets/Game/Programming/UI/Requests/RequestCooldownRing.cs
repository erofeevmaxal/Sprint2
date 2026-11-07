using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RequestCooldownRing : MaskableGraphic
    {
        private const int Segments = 36;
        private static readonly Color Track = new Color32(81, 98, 86, 255);
        private static readonly Color Ready = new Color32(197, 243, 107, 255);
        private static readonly Color Waiting = new Color32(255, 196, 75, 255);
        private float progress;
        private bool waiting;

        internal void Show(float fraction, bool pending)
        {
            if (Mathf.Approximately(progress, fraction) && waiting == pending) return;
            progress = fraction;
            waiting = pending;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Arc(mesh, 1, Track);
            Arc(mesh, progress, waiting ? Waiting : Ready);
        }

        private void Arc(VertexHelper mesh, float fraction, Color ink)
        {
            if (fraction <= 0) return;

            var rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f - 1;
            int count = Mathf.CeilToInt(Segments * fraction);
            int start = mesh.currentVertCount;
            for (int i = 0; i <= count; i++)
            {
                float angle = 2 * Mathf.PI * Mathf.Min(fraction, i / (float)Segments);
                var direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                mesh.AddVert(rect.center + direction * radius, ink, Vector2.zero);
                mesh.AddVert(rect.center + direction * (radius - 4), ink, Vector2.zero);
                if (i == 0) continue;

                int index = start + 2 * i;
                mesh.AddTriangle(index - 2, index - 1, index);
                mesh.AddTriangle(index - 1, index + 1, index);
            }
        }
    }
}

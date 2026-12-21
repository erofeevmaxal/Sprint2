using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming.Rules
{
    // Coordinates in a 20-unit square; the graphic scales with the enclosing Canvas.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RuleIcon : MaskableGraphic
    {
        [SerializeField] private string symbol;

        public void Set(string value)
        {
            symbol = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            switch (symbol)
            {
                case "Route":
                    float length = rectTransform.rect.width;
                    Path(0, 10, length, 10);
                    Path(length * 0.55f - 7, 16, length * 0.55f, 10, length * 0.55f - 7, 4);
                    break;
                case "Turn": Path(3, 3, 3, 10, 7, 15, 17, 15); Path(12, 20, 17, 15, 12, 10); break;
                case "Health": Path(7, 2, 13, 2, 13, 7, 18, 7, 18, 13, 13, 13, 13, 18, 7, 18, 7, 13, 2, 13, 2, 7, 7, 7, 7, 2); break;
                case "Damaged":
                    Path(1, 10, 5, 10, 8, 18, 12, 2, 15, 10, 19, 10); break;
                case "Died":
                    Path(3, 5, 3, 15, 17, 15, 17, 5, 3, 5); Path(10, 15, 10, 19);
                    Path(5, 8, 8, 12); Path(5, 12, 8, 8); Path(12, 8, 15, 12); Path(12, 12, 15, 8); break;
                case "Signal": Ring(10, 10, 3); Ring(10, 10, 8); break;
                case "SendSignal": Path(4, 1, 4, 18, 17, 16, 15, 9, 4, 10); break;
                case "Move": Path(3, 10, 18, 18, 11, 2, 9, 9, 3, 10); break;
                case "Enemy":
                    Path(1, 10, 5, 15, 10, 17, 15, 15, 19, 10, 15, 5, 10, 3, 5, 5, 1, 10);
                    Ring(10, 10, 3); break;
                case "Shoot":
                    Ring(10, 10, 6);
                    Path(10, 0, 10, 6); Path(10, 14, 10, 20); Path(0, 10, 6, 10); Path(14, 10, 20, 10); break;
                case "AtPoint": Ring(10, 12, 6); Path(5, 9, 10, 1, 15, 9); Ring(10, 12, 1); break;
                case "Paint": Path(4, 5, 15, 5, 15, 15, 4, 15, 4, 5); Path(17, 8, 17, 12); Path(7, 8, 7, 12); break;
                case "Always": Path(2, 9, 8, 3, 18, 17); break;
                case "Nearby": Ring(10, 10, 8); Ring(10, 10, 3); Path(10, 10, 18, 18); break;
                case "Wait": Ring(10, 10, 8); Path(10, 16, 10, 10, 14, 8); break;
                case "Retreat": Path(3, 17, 3, 4, 16, 4); Path(3, 4, 17, 18); break;
                case "Patrol":
                    Path(2, 12, 2, 15, 17, 15, 13, 19); Path(18, 8, 18, 5, 3, 5, 7, 1); break;
                case "Explore": Ring(8, 12, 6); Path(12, 8, 18, 2); break;
                case "Zone": Path(4, 1, 4, 18, 17, 18, 14, 13, 17, 8, 4, 8); break;
                case "Stop": Path(4, 4, 4, 16, 16, 16, 16, 4, 4, 4); break;
                case "Copy": Path(2, 6, 2, 19, 14, 19); Path(6, 1, 6, 15, 18, 15, 18, 1, 6, 1); break;
                case "Paste": Path(6, 16, 3, 16, 3, 1, 17, 1, 17, 16, 14, 16);
                    Path(7, 14, 7, 18, 13, 18, 13, 14, 7, 14); Path(7, 9, 13, 9); Path(7, 6, 13, 6); break;
                case "Clear": Path(2, 16, 18, 16); Path(7, 19, 13, 19);
                    Path(4, 13, 5, 2, 15, 2, 16, 13); Path(10, 13, 10, 5); break;
                case "Close": Path(4, 4, 16, 16); Path(4, 16, 16, 4); break;
                case "Open": Path(6, 18, 14, 10, 6, 2); break;
                case "Fold": Path(14, 18, 6, 10, 14, 2); break;
                case "Add": Path(10, 3, 10, 17); Path(3, 10, 17, 10); break;
                case "Down": Path(4, 13, 10, 7, 16, 13); break;
                case "Direction": Path(10, 2, 10, 18); Path(3, 11, 10, 18, 17, 11); break;
                case "Ribbon":
                    var size = rectTransform.rect;
                    float shoulder = size.xMax - size.width * 0.22f;
                    mesh.AddVert(size.min, color, Vector2.zero);
                    mesh.AddVert(new Vector2(size.xMin, size.yMax), color, Vector2.zero);
                    mesh.AddVert(new Vector2(shoulder, size.yMax), color, Vector2.zero);
                    mesh.AddVert(new Vector2(size.xMax, size.center.y), color, Vector2.zero);
                    mesh.AddVert(new Vector2(shoulder, size.yMin), color, Vector2.zero);
                    mesh.AddTriangle(0, 1, 2);
                    mesh.AddTriangle(0, 2, 4);
                    mesh.AddTriangle(2, 3, 4);
                    break;
            }

            void Ring(float x, float y, float radius)
            {
                var last = new Vector2(x + radius, y);
                for (int i = 1; i <= 20; i++)
                {
                    float angle = Mathf.PI * i / 10;
                    var next = new Vector2(x + radius * Mathf.Cos(angle), y + radius * Mathf.Sin(angle));
                    Line(last, next);
                    last = next;
                }
            }

            void Path(params float[] points)
            {
                for (int i = 2; i < points.Length; i += 2)
                    Line(new Vector2(points[i-2], points[i-1]), new Vector2(points[i], points[i+1]));
            }

            void Line(Vector2 a, Vector2 b)
            {
                var normal = Vector2.Perpendicular((b - a).normalized) * 0.9f;
                int first = mesh.currentVertCount;
                Vertex(a + normal);
                Vertex(b + normal);
                Vertex(b - normal);
                Vertex(a - normal);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }

            void Vertex(Vector2 p)
            {
                var rect = rectTransform.rect;
                mesh.AddVert(rect.min + p * (symbol == "Route" ? 1 : rect.width / 20), color, Vector2.zero);
            }
        }
    }
}

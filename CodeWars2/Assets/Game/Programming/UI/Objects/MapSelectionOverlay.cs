using System.Collections.Generic;
using Sprint2.Arena.Zones;
using Sprint2.Programming.Model;
using Sprint2.Programming.Model.Expressions;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Programming
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapSelectionOverlay : MaskableGraphic
    {
        private const int CircleSegments = 32;
        private static readonly Color Shadow = new Color32(18, 23, 20, 255);
        private static readonly Color Outline = new Color32(197, 243, 107, 255);
        private static readonly Color ActiveOutline = new Color32(255, 196, 75, 255);
        private static readonly Vector2 FlagSize = new Vector2(15, 19);

        public Toggle ShowSelections;

        private readonly List<Marker> markers = new List<Marker>();
        private MapReference selected;
        private Vector2? draftCorner;

        internal bool Visible => ShowSelections.isOn;

        internal void Refresh(Camera camera, MapObjectTargets objects, MapAreaTargets areas,
            IReadOnlyCollection<MapReference> references, MapReference selectedReference, Vector2? firstCorner)
        {
            var viewport = rectTransform.rect;
            selected = selectedReference;
            markers.Clear();
            if (Visible)
            {
                foreach (var reference in references)
                    if (TryProject(camera, viewport, reference, objects, areas, out var bounds) && viewport.Overlaps(bounds))
                        markers.Add(new Marker(reference, bounds));
            }

            draftCorner = firstCorner.HasValue ? Project(camera, viewport, firstCorner.Value) : (Vector2?)null;
            SetVerticesDirty();
        }

        internal bool HasMarker(MapReference reference) => markers.Exists(marker => marker.Reference.Equals(reference));

        internal MapReference Hit(Vector2 point, bool picking)
        {
            if (!Visible) return default;

            MapReference hit = default;
            float best = float.PositiveInfinity;
            int bestPriority = -1;
            foreach (var marker in markers)
            {
                var bounds = marker.Bounds;
                var offset = point - bounds.center;
                bool area = IsArea(marker.Reference.Kind);
                if (!Rect.MinMaxRect(bounds.xMin - 4, bounds.yMin - 4, bounds.xMax + 4, bounds.yMax + 4).Contains(point)) continue;

                if (marker.Reference.Kind == MapReferenceKind.Object)
                {
                    var radius = bounds.size * 0.5f + Vector2.one * 4;
                    if (new Vector2(offset.x / radius.x, offset.y / radius.y).sqrMagnitude > 1) continue;
                }

                if (picking && area && Rect.MinMaxRect(bounds.xMin + 4, bounds.yMin + 4, bounds.xMax - 4, bounds.yMax - 4).Contains(point)) continue;

                int priority = area ? 0 : marker.Reference.Kind == MapReferenceKind.Point ? 2 : 1;
                if (priority < bestPriority || (priority == bestPriority && offset.sqrMagnitude >= best)) continue;

                bestPriority = priority;
                best = offset.sqrMagnitude;
                hit = marker.Reference;
            }
            return hit;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach (var marker in markers)
                if (IsArea(marker.Reference.Kind)) Draw(mesh, marker);
            foreach (var marker in markers)
                if (!IsArea(marker.Reference.Kind)) Draw(mesh, marker);
            if (draftCorner.HasValue) Flag(mesh, draftCorner.Value, ActiveOutline);
        }

        private void Draw(VertexHelper mesh, Marker marker)
        {
            Color ink = marker.Reference.Equals(selected) ? ActiveOutline : Outline;
            var bounds = marker.Bounds;
            switch (marker.Reference.Kind)
            {
                case MapReferenceKind.Point:
                    Flag(mesh, bounds.min, ink);
                    break;
                case MapReferenceKind.Object:
                    Ring(mesh, bounds, 5, Shadow);
                    Ring(mesh, bounds, 2.5f, ink);
                    break;
                default:
                    Rectangle(mesh, bounds, 5, Shadow);
                    Rectangle(mesh, bounds, 2.5f, ink);
                    break;
            }
        }

        private static bool TryProject(Camera camera, Rect viewport, MapReference reference, MapObjectTargets objects,
            MapAreaTargets areas, out Rect bounds)
        {
            bounds = default;
            switch (reference.Kind)
            {
                case MapReferenceKind.Object:
                    if (!objects.TryGet(reference.Id, out var target)) return false;
                    var radius = Vector2.one * target.Radius;
                    bounds = Project(camera, viewport, new Rect(target.Center - radius, radius * 2));
                    return true;
                case MapReferenceKind.Point:
                    bounds = new Rect(Project(camera, viewport, Point(reference.Minimum)), FlagSize);
                    return true;
                case MapReferenceKind.Zone:
                    if (!areas.TryGetZone(reference.Id, out var zone)) return false;
                    float outset = ZoneBounds.BorderOutset;
                    var visualZone = Rect.MinMaxRect(zone.xMin - outset, zone.yMin - outset, zone.xMax + outset, zone.yMax + outset);
                    bounds = AreaOutline(Project(camera, viewport, visualZone));
                    return true;
                case MapReferenceKind.Rectangle:
                    var minimum = Point(reference.Minimum);
                    bounds = AreaOutline(Project(camera, viewport, new Rect(minimum, Point(reference.Maximum) - minimum)));
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsArea(MapReferenceKind kind) => kind == MapReferenceKind.Zone || kind == MapReferenceKind.Rectangle;

        private static Rect AreaOutline(Rect bounds)
        {
            const float outset = 3.5f;
            return Rect.MinMaxRect(bounds.xMin - outset, bounds.yMin - outset, bounds.xMax + outset, bounds.yMax + outset);
        }
        private static Vector2 Point(PositionValue point) => new Vector2(point.X, point.Y);

        private static Vector2 Project(Camera camera, Rect viewport, Vector2 position) =>
            viewport.min + Vector2.Scale(viewport.size, camera.WorldToViewportPoint(position));

        private static Rect Project(Camera camera, Rect viewport, Rect bounds)
        {
            var minimum = Project(camera, viewport, bounds.min);
            return new Rect(minimum, Project(camera, viewport, bounds.max) - minimum);
        }

        private static void Ring(VertexHelper mesh, Rect bounds, float width, Color ink)
        {
            var radius = bounds.size * 0.5f;
            var halfWidth = Vector2.one * (width * 0.5f);
            var inner = Vector2.Max(Vector2.zero, radius - halfWidth);
            var outer = radius + halfWidth;
            int start = mesh.currentVertCount;
            for (int i = 0; i < CircleSegments; i++)
            {
                float angle = i * (2 * Mathf.PI / CircleSegments);
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(bounds.center + Vector2.Scale(direction, inner), ink, Vector2.zero);
                mesh.AddVert(bounds.center + Vector2.Scale(direction, outer), ink, Vector2.zero);

                int current = start + i * 2;
                int next = start + ((i + 1) % CircleSegments) * 2;
                mesh.AddTriangle(current, current + 1, next + 1);
                mesh.AddTriangle(current, next + 1, next);
            }
        }

        private static void Rectangle(VertexHelper mesh, Rect bounds, float width, Color ink)
        {
            float half = width * 0.5f;
            Quad(mesh, new Rect(bounds.xMin - half, bounds.yMin - half, bounds.width + width, width), ink);
            Quad(mesh, new Rect(bounds.xMin - half, bounds.yMax - half, bounds.width + width, width), ink);
            Quad(mesh, new Rect(bounds.xMin - half, bounds.yMin + half, width, Mathf.Max(0, bounds.height - width)), ink);
            Quad(mesh, new Rect(bounds.xMax - half, bounds.yMin + half, width, Mathf.Max(0, bounds.height - width)), ink);
        }

        private static void Flag(VertexHelper mesh, Vector2 point, Color ink)
        {
            Quad(mesh, new Rect(point - Vector2.one, new Vector2(4, FlagSize.y + 2)), Shadow);
            Quad(mesh, new Rect(point, new Vector2(2, FlagSize.y)), ink);
            Quad(mesh, new Rect(point + new Vector2(1, 8), new Vector2(FlagSize.x + 1, 12)), Shadow);
            Quad(mesh, new Rect(point + new Vector2(2, 9), new Vector2(FlagSize.x - 1, 10)), ink);
        }

        private static void Quad(VertexHelper mesh, Rect bounds, Color ink)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(bounds.min, ink, Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMin, bounds.yMax), ink, Vector2.zero);
            mesh.AddVert(bounds.max, ink, Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMax, bounds.yMin), ink, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        private readonly struct Marker
        {
            internal readonly MapReference Reference;
            internal readonly Rect Bounds;

            internal Marker(MapReference reference, Rect bounds)
            {
                Reference = reference;
                Bounds = bounds;
            }
        }
    }
}

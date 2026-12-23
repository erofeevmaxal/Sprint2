using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private sealed class PathView
        {
            internal Waypoint Path;
            internal readonly List<RuleButton> Nodes = new();
            internal readonly List<RuleButton> Arrows = new();
        }

        private readonly List<PathView> paths = new();
        private Waypoint draftPath;
        private RuleButton finishPath, undoVertex;

        private (string, Action)[] PathOptions(RuleBlock block, Action done)
        {
            var options = new List<(string, Action)>();
            void Assign(Waypoint path)
            {
                block.Point = path.Id;
                block.End = 0;
                done();
            }

            foreach (var path in book.Points)
            {
                if (!path.IsPath) continue;
                string name = PointName(path.Id);
                options.Add((training ? name : $"{name} · {path.Vertices.Count}", () => Assign(path)));
            }

            options.Add(("+ Нарисовать путь", () =>
            {
                Dismiss();
                chosen = null;
                placePoint = Assign;
                draftPath = new Waypoint { Name = "1", Vertices = new() };
                RebuildPins();
                Visibility();
                if (!training) Notify("Отметьте точки по порядку. Можно нажать на метку. Esc — отмена");
                else if (practice) Notify("Отметь точки по порядку\nEsc для отмены");
            }));
            return options.ToArray();
        }

        private void AddVertex(Vector2 at, Vector2 screen)
        {
            var vertex = new RouteVertex { Position = CoursePoint(at) };
            foreach (var pair in pins)
            {
                if (!Contains(pair.Value.Rect, screen)) continue;
                vertex.Marker = pair.Key.Id;
                vertex.Position = pair.Key.Position;
                break;
            }
            var vertices = draftPath.Vertices;
            if (vertices.Count > 0 && Vector2.Distance(vertices[^1].Position, vertex.Position) < 0.1f) return;
            vertices.Add(vertex);
            RebuildPins();
        }

        private void FinishPath()
        {
            if (draftPath == null || draftPath.Vertices.Count < 2) return;
            var apply = placePoint;
            var path = book.AddPath(draftPath.Vertices);
            CancelPick();
            apply(path);
        }

        private bool OverPathTools(Vector2 screen) => draftPath != null &&
            (Contains(finishPath.Rect, screen) || Contains(undoVertex.Rect, screen));

        private void BuildPaths()
        {
            paths.Clear();
            foreach (var path in book.Points)
                if (path.IsPath) BuildPath(path);
            if (draftPath == null) return;
            BuildPath(draftPath);
            undoVertex = ButtonAt(Pins, -116, EditorTop, 112, 34, "Шаг назад", Item, () =>
            {
                draftPath.Vertices.RemoveAt(draftPath.Vertices.Count - 1);
                RebuildPins();
            });
            undoVertex.interactable = draftPath.Vertices.Count > 0;
            finishPath = ButtonAt(Pins, 4, EditorTop, 112, 34, "Готово", Done, FinishPath);
            undoVertex.Rect.anchorMin = undoVertex.Rect.anchorMax = new Vector2(0.5f, 1);
            finishPath.Rect.anchorMin = finishPath.Rect.anchorMax = new Vector2(0.5f, 1);
            finishPath.Caption.color = Ink;
            finishPath.interactable = draftPath.Vertices.Count >= 2;
        }

        private void BuildPath(Waypoint path)
        {
            var view = new PathView { Path = path };
            paths.Add(view);
            for (int i = 1; i < path.Vertices.Count; i++)
            {
                var arrow = ButtonAt(Pins, 0, 0, 20, 20, "", Color.clear, null, "Route");
                arrow.Rect.pivot = Vector2.one * 0.5f;
                arrow.Icon.color = Gold;
                view.Arrows.Add(arrow);
            }
            for (int i = 0; i < path.Vertices.Count; i++)
            {
                var node = ButtonAt(Pins, 0, 0, i == 0 ? 34 : 23, 23,
                    i == 0 ? path.Name : (i + 1).ToString(), Ink, null);
                node.Rect.pivot = Vector2.one * 0.5f;
                node.Caption.color = Gold;
                node.Caption.fontSize = 13;
                view.Nodes.Add(node);
            }
        }

        private void DrawPaths(Camera camera)
        {
            foreach (var view in paths)
            {
                Vector2 previous = default;
                for (int i = 0; i < view.Nodes.Count; i++)
                {
                    var v = view.Path.Vertices[i];
                    var mark = book.Find(v.Marker);
                    var uv = camera.WorldToViewportPoint(mark?.Position ?? v.Position);
                    var pos = new Vector2(uv.x * Pins.rect.width, (uv.y - 1) * Pins.rect.height);
                    var node = view.Nodes[i];
                    node.Rect.anchoredPosition = pos + (mark != null ? Vector2.up * 29 : Vector2.zero);
                    bool missing = mark == null && v.Marker != 0;
                    bool highlighted = !missing && view.Path == chosen;
                    node.image.color = missing ? Error : highlighted ? Gold : Ink;
                    node.Caption.color = highlighted ? Ink : Gold;
                    if (i > 0)
                    {
                        var arrow = view.Arrows[i - 1];
                        var delta = pos - previous;
                        arrow.Rect.anchoredPosition = (pos + previous) / 2;
                        arrow.Rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                        arrow.Icon.rectTransform.sizeDelta = new Vector2(delta.magnitude, 20);
                    }
                    previous = pos;
                }
            }
        }
    }
}

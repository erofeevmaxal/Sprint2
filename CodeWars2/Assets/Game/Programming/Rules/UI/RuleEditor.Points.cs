using System;
using System.Collections.Generic;
using Sprint2.Robots;
using Sprint2.WorldObjects.Selection;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private readonly Dictionary<Waypoint, RuleButton> pins = new();
        private readonly MapObjectTargets objects = new();
        private Action<Waypoint> placePoint;
        private bool pickObject, pickRobot;
        private Waypoint moving;
        private Waypoint chosen;
        private RuleButton remove;
        private Vector2 markerPress;
        private bool pinHeld;

        private string PointName(int id) => book.Find(id) is Waypoint p
            ? (p.IsPath ? "Путь " : p.IsObject ? "Объект " : "Позиция ") + p.Name : "Выберите метку";

        private (string, Action)[] PointOptions(RuleBlock block, bool end, Action done, bool pathStart = false)
        {
            var options = new List<(string, Action)>();
            void Assign(Waypoint marker)
            {
                if (end) block.End = marker.Id;
                else if (pathStart) block.Point = marker.Id;
                else if (block.HasTarget || block.Sight || block.RobotFilter || block.Kind == BlockKind.SendSignal)
                    block.SetTarget(RuleTarget.Point, marker.Id);
                else block.Point = marker.Id;
                done();
            }

            foreach (var marker in book.Points)
                if (!marker.IsPath && (!block.RobotFilter || marker.IsObject) &&
                    (block.Kind is not (BlockKind.Died or BlockKind.Health) || marker.IsRobot) && (!Foundation || marker == TrainingTargetPoint))
                    options.Add((PointName(marker.Id), () => Assign(marker)));

            if (Foundation) return options.ToArray();
            if (!block.RobotFilter) options.Add(("+ Позиция на карте", () => Pick(false)));
            options.Add(("+ Объект на карте", () => Pick(true)));
            return options.ToArray();

            void Pick(bool onObject)
            {
                Dismiss();
                placePoint = Assign;
                pickObject = onObject;
                pickRobot = block.Kind is BlockKind.Died or BlockKind.Health;
                Visibility();
                // In guided lessons the card already points to the exact cell.
                if (InCourse) return;
                if (practice)
                {
                    string target = pickRobot ? "Выбери робота" : onObject ? "Выбери объект" : "Укажи позицию";
                    Notify($"{target}\nEsc для отмены");
                }
                else Notify(pickRobot ? "Выберите робота на поле · Esc для отмены" :
                    onObject ? "Выберите объект на поле · Esc для отмены" : "Укажите позицию · Esc для отмены");
            }
        }

        private void CancelPick()
        {
            placePoint = null;
            pickObject = pickRobot = false;
            if (draftPath != null)
            {
                draftPath = null;
                RebuildPins();
            }
            pinHeld = false;
            moving = chosen = null;
            HideHint();
            Visibility();
        }

        private void RebuildPins()
        {
            ResetChildren(Pins);
            pins.Clear();
            leaders.Clear();
            BuildPaths();
            foreach (var marker in book.Points)
            {
                if (marker.IsPath) continue;
                var line = ButtonAt(Pins, 0, 0, 0, 2, "", marker.IsObject ? Active : Gold, null);
                line.Rect.pivot = new Vector2(0, .5f);
                line.image.sprite = null;
                line.image.raycastTarget = false;
                line.Rect.SetAsFirstSibling();
                line.gameObject.SetActive(false);
                leaders.Add(marker, line.Rect);
                var pin = ButtonAt(Pins, 0, 0, 31, 31, marker.Name, Ink, null);
                pin.Caption.color = marker.IsObject ? Active : Gold;
                pin.Caption.fontSize = 17;
                pin.Rect.pivot = Vector2.one * 0.5f;
                pins.Add(marker, pin);
            }
            remove = ButtonAt(Pins, 0, 0, 25, 25, "", Error, DeletePoint, "Close");
            remove.Rect.pivot = Vector2.one * 0.5f;
            remove.gameObject.SetActive(false);
        }

        private void DeletePoint()
        {
            var marker = chosen;
            if (marker == null) return;
            book.Points.Remove(marker);
            MarkerDeleted?.Invoke();
            chosen = null;
            RebuildPins();
            Changed();
        }

        private void LayoutRobotPin(RectTransform pin, Vector2 center, float units)
        {
            float size = Mathf.Min(pin.rect.width / 1.3f, units * 1.15f);
            pin.localScale = Vector3.one * (size / pin.rect.width);
            pin.anchoredPosition = center;
        }

        private void UpdateObjectMarks()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var manager = world.EntityManager;
            bool removed = false;
            for (int i = book.Points.Count - 1; i >= 0; i--)
            {
                var marker = book.Points[i];
                if (!marker.IsObject) continue;
                if (marker.IsRobot && !manager.HasComponent<RobotIdentity>(marker.Bound))
                {
                    if (chosen == marker) chosen = null;
                    book.Points.RemoveAt(i);
                    removed = true;
                    continue;
                }
                if (marker.Bound == Entity.Null)
                {
                    objects.Refresh();
                    if (objects.TryGet(marker.ObjectId, out var item)) marker.Bound = item.Entity;
                }

                bool present = manager.HasComponent<LocalTransform>(marker.Bound) &&
                    manager.HasComponent<ObjectReferenceId>(marker.Bound) &&
                    manager.GetComponentData<ObjectReferenceId>(marker.Bound).Value == marker.ObjectId;
                pins[marker].Caption.color = present ? Active : new Color32(255, 112, 115, 255);
                if (present) marker.Position = (Vector2)manager.GetComponentData<LocalTransform>(marker.Bound).Position.xy;
            }

            if (!removed) return;
            RebuildPins();
            Changed();
        }

        internal void MapInput(Camera camera, Rect arena, Rect hand, Vector2 pointer, bool down, bool up)
        {
            if (Foundation || camera == null || dragging) return;
            var screen = new Vector2(pointer.x, Screen.height - pointer.y);
            bool canPlace = arena.Contains(pointer) && !hand.Contains(pointer) && !Covers(screen);
            var uv = new Vector3((pointer.x - arena.xMin) / arena.width, (arena.yMax - pointer.y) / arena.height,
                -camera.transform.position.z);
            Vector2 point = camera.ViewportToWorldPoint(uv);
            DrawPaths(camera);
            if (down && canPlace && !Contains(remove.Rect, screen) && !OverPathTools(screen))
            {
                chosen = null;
                if (draftPath != null) AddVertex(point, screen);
                else if (Picking)
                {
                    if (pickObject) objects.Refresh();
                    int id = pickObject ? objects.Find(point) : 0;
                    if (pickRobot && (!objects.TryGet(id, out var robot) ||
                        !World.DefaultGameObjectInjectionWorld.EntityManager.HasComponent<RobotIdentity>(robot.Entity)))
                    {
                        Notify("Выберите робота на поле.");
                        return;
                    }
                    if (pickObject && id == 0)
                    {
                        Notify("Здесь нет объекта. Выберите робота, блок, ворота или постройку.");
                        return;
                    }
                    var apply = placePoint;
                    CancelPick();
                    var marker = book.Place(CoursePoint(point), id);
                    if (id != 0 && objects.TryGet(id, out var item))
                    {
                        marker.Bound = item.Entity;
                        marker.Position = item.Center;
                    }
                    RebuildPins();
                    apply(marker);
                }
                else
                {
                    foreach (var path in paths)
                        if (Contains(path.Nodes[0].Rect, screen)) chosen = path.Path;

                    foreach (var pair in pins)
                    {
                        if (!Contains(pair.Value.Rect, screen) || FixedCourseMarker(pair.Key)) continue;
                        chosen = pair.Key;
                        markerPress = pointer;
                        break;
                    }
                }
            }

            if (down) pinHeld = canPlace && chosen != null && !chosen.IsObject && !chosen.IsPath && !Contains(remove.Rect, screen);
            if (pinHeld && moving == null && Vector2.Distance(pointer, markerPress) > 5)
            {
                moving = chosen;
                Visibility();
            }
            if (up || (Mouse.current != null && !Mouse.current.leftButton.isPressed))
            {
                if (moving != null)
                {
                    if (up && canPlace)
                    {
                        moving.Position = CoursePoint(point);
                        Save();
                    }
                    moving = null;
                    chosen = null;
                    Visibility();
                }
                pinHeld = false;
            }

            occupiedPins.Clear();
            foreach (var path in paths)
                if (path.Nodes.Count > 0) occupiedPins.Add(path.Nodes[0].Rect.anchoredPosition);
            foreach (var pair in pins)
            {
                var position = pair.Key == moving ? point : pair.Key.Position;
                var projected = camera.WorldToViewportPoint(position);
                var rect = pair.Value.Rect;
                rect.gameObject.SetActive(projected.x >= 0 && projected.x <= 1 && projected.y >= 0 && projected.y <= 1);
                var center = new Vector2(projected.x * Pins.rect.width, (projected.y - 1) * Pins.rect.height);
                center = SeparatePin(pair.Key, center, rect.gameObject.activeSelf);
                if (pair.Key.IsRobot)
                    LayoutRobotPin(rect, center, Pins.rect.height / (2 * camera.orthographicSize));
                else
                {
                    rect.localScale = Vector3.one;
                    rect.anchoredPosition = center;
                }
                var tint = pair.Key.IsObject ? pair.Value.Caption.color : Gold;
                pair.Value.image.color = chosen == pair.Key ? tint : Ink;
                pair.Value.Caption.color = chosen == pair.Key ? Ink : tint;
            }
            var selectedPin = chosen == null ? null : chosen.IsPath
                ? paths.Find(path => path.Path == chosen)?.Nodes[0] : pins[chosen];
            bool showRemove = selectedPin != null && moving == null && !Picking && selectedPin.gameObject.activeSelf;
            remove.gameObject.SetActive(showRemove);
            if (showRemove)
            {
                var pin = selectedPin.Rect.anchoredPosition;
                remove.Rect.anchoredPosition = pin + new Vector2(0, pin.y < -46 ? 32 : -32);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private readonly Dictionary<Waypoint, RuleButton> pins = new();
        private Action<Waypoint> placePoint;
        private Waypoint moving;
        private Waypoint chosen;
        private RuleButton remove;
        private Vector2 markerPress;
        private bool pinHeld;

        private string PointName(int id) => book.Find(id) is Waypoint p ? "Метка " + p.Name : "Выберите метку";

        private (string, Action)[] PointOptions(RuleBlock block, bool end, Action done)
        {
            var options = new List<(string, Action)>();
            void Assign(Waypoint marker)
            {
                if (end) block.End = marker.Id;
                else
                {
                    block.Point = marker.Id;
                    if (block.HasTarget) block.Target = RuleTarget.Point;
                }
                done();
            }

            foreach (var marker in book.Points)
                if (!Foundation || marker == TrainingTargetPoint)
                    options.Add(("Метка " + marker.Name, () => Assign(marker)));

            if (Foundation) return options.ToArray();
            options.Add(("+ На карте", () =>
            {
                Dismiss();
                placePoint = Assign;
                Visibility();
                Notify("Укажите точку на поле · Esc для отмены");
            }));
            return options.ToArray();
        }

        private void CancelPick()
        {
            placePoint = null;
            pinHeld = false;
            moving = chosen = null;
            HideHint();
            Visibility();
        }

        private void RebuildPins()
        {
            ResetChildren(Pins);
            pins.Clear();
            foreach (var marker in book.Points)
            {
                var pin = ButtonAt(Pins, 0, 0, 31, 31, marker.Name, Ink, null);
                pin.Caption.color = Gold;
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
            void Delete()
            {
                book.Points.Remove(marker);
                chosen = null;
                RebuildPins();
                Changed();
            }

            if (book.Programs.Exists(p => p.Lines.Exists(l => l.Uses(marker.Id))))
                Confirm(remove.Rect, $"Удалить метку {marker.Name} из программ?", Delete);
            else Delete();
        }

        internal void MapInput(Camera camera, Rect arena, Rect hand, Vector2 pointer, bool down, bool up)
        {
            if (Foundation || camera == null || dragging) return;
            var screen = new Vector2(pointer.x, Screen.height - pointer.y);
            bool canPlace = arena.Contains(pointer) && !hand.Contains(pointer) && !Covers(screen);
            var uv = new Vector3((pointer.x - arena.xMin) / arena.width, (arena.yMax - pointer.y) / arena.height,
                -camera.transform.position.z);
            Vector2 point = camera.ViewportToWorldPoint(uv);
            if (down && canPlace && !Contains(remove.Rect, screen))
            {
                chosen = null;
                if (Picking)
                {
                    var apply = placePoint;
                    CancelPick();
                    var marker = book.Place(CoursePoint(point));
                    RebuildPins();
                    apply(marker);
                }
                else
                {
                    foreach (var pair in pins)
                    {
                        if (!Contains(pair.Value.Rect, screen)) continue;
                        chosen = pair.Key;
                        markerPress = pointer;
                        break;
                    }
                }
            }

            if (down) pinHeld = canPlace && chosen != null && !Contains(remove.Rect, screen);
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

            foreach (var pair in pins)
            {
                var position = pair.Key == moving ? point : pair.Key.Position;
                var projected = camera.WorldToViewportPoint(position);
                var rect = pair.Value.Rect;
                rect.gameObject.SetActive(projected.x >= 0 && projected.x <= 1 && projected.y >= 0 && projected.y <= 1);
                rect.anchoredPosition = new Vector2(projected.x * Pins.rect.width, (projected.y - 1) * Pins.rect.height);
                pair.Value.image.color = chosen == pair.Key ? Gold : Ink;
                pair.Value.Caption.color = chosen == pair.Key ? Ink : Gold;
            }
            bool showRemove = chosen != null && moving == null && !Picking && pins[chosen].gameObject.activeSelf;
            remove.gameObject.SetActive(showRemove);
            if (showRemove)
            {
                var pin = pins[chosen].Rect.anchoredPosition;
                remove.Rect.anchoredPosition = pin + new Vector2(0, pin.y < -46 ? 32 : -32);
            }
        }
    }
}

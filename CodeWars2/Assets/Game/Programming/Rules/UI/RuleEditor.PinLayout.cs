using System.Collections.Generic;
using UnityEngine;

namespace Sprint2.Programming.Rules
{
    public sealed partial class RuleEditor
    {
        private readonly Dictionary<Waypoint, RectTransform> leaders = new();
        private readonly List<Vector2> occupiedPins = new();

        private Vector2 SeparatePin(Waypoint marker, Vector2 center, bool visible)
        {
            var line = leaders[marker];
            if (!visible || marker == moving)
            {
                line.gameObject.SetActive(false);
                return center;
            }

            var size = Pins.rect.size;
            var display = center;
            for (int ring = 0; ring <= occupiedPins.Count; ring++)
            {
                int count = Mathf.Max(1, ring * 8);
                for (int i = 0; i < count; i++)
                {
                    float a = 2 * Mathf.PI * i / count;
                    var p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (ring * 36);
                    if (p.x < 16 || p.x > size.x - 16 || p.y > -16 || p.y < 16 - size.y) continue;
                    if (Crowded(p)) continue;
                    display = p;
                    break;
                }
                if (display != center || !Crowded(center)) break;
            }

            occupiedPins.Add(display);
            line.gameObject.SetActive(display != center);
            if (display == center) return center;
            var delta = display - center;
            line.anchoredPosition = center;
            line.sizeDelta = new Vector2(delta.magnitude, 2);
            line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            return display;
        }

        private bool Crowded(Vector2 point)
        {
            foreach (var other in occupiedPins)
                if (Mathf.Abs(point.x - other.x) < 33 && Mathf.Abs(point.y - other.y) < 33) return true;
            return false;
        }
    }
}

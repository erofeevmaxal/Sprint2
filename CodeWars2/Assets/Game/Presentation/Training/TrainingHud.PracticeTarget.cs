using Sprint2.Match;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Training
{
    public sealed partial class TrainingHud
    {
        private bool atPracticeEdge;

        private bool PracticeTarget(out Vector3 point, out string label)
        {
            point = default;
            label = null;
            if (practiceResult.Counted || !lastPracticeCard.HasValue || PracticeInputFeedback != null) return false;
            var cue = lastPracticeCard.Value.Item1;
            var target = PracticeFocus(ShowAssignment ? PracticeCue.Assign : cue, practiceRound);
            label = target.label;
            return target.entity != Entity.Null && Position(target.entity, out point);
        }

        // Only point at a live object that explains the current line of coaching.
        private static (Entity entity, string label) PracticeFocus(PracticeCue cue, PracticeRound round) => cue switch
        {
            PracticeCue.Assign => (round.BlueAwaitingProgram, "Без программы"),
            PracticeCue.Shelter => (round.BlueInDanger, "Под угрозой"),
            PracticeCue.Contact => (round.LiveRed, "Соперник"),
            PracticeCue.Defend => (round.BlueBase, "Своя база"),
            PracticeCue.Attack => (round.RedBase, "Красная база"),
            _ => (Entity.Null, null)
        };

        private bool PlacePracticeMarker(RectTransform viewport, Vector3 projected, ref Vector3 onCanvas, ref string label)
        {
            if (projected.z <= 0) return false;
            var area = viewport.rect;
            // Keep the full caption clear of the robot cards, the top lesson card and the sides.
            var tag = (RectTransform)TargetName.transform.parent;
            float side = tag.rect.width / 2 + 6;
            var bounds = Rect.MinMaxRect(area.xMin + side, area.yMin + 98,
                area.xMax - side, area.yMax - Mathf.Max(45, CardBottom + 17));
            if (bounds.width <= 0 || bounds.height <= 0) return false;

            var local = area.min + Vector2.Scale(projected, area.size);
            var anchored = ConstrainPracticeMarker(local, bounds, out string direction);
            onCanvas = viewport.TransformPoint(anchored);
            var screen = RectTransformUtility.WorldToScreenPoint(null, onCanvas);
            if (Controls.Editor.Covers(screen) || Covers(screen)) return false;
            bool edge = direction != null;
            if (atPracticeEdge != edge)
            {
                // Use a label only when the target itself is off screen.
                for (int i = 0; i < Target.childCount; i++)
                    if (Target.GetChild(i) != tag) Target.GetChild(i).gameObject.SetActive(!edge);
                atPracticeEdge = edge;
            }
            if (tag.gameObject.activeSelf != edge) tag.gameObject.SetActive(edge);
            if (edge) label = direction + " " + label;
            return true;
        }

        private static Vector2 ConstrainPracticeMarker(Vector2 target, Rect bounds, out string direction)
        {
            direction = null;
            Vector2 delta = target - bounds.center;
            Vector2 half = bounds.size / 2;
            float x = Mathf.Abs(delta.x) / half.x;
            float y = Mathf.Abs(delta.y) / half.y;
            float limit = Mathf.Max(x, y);
            if (limit <= 1) return target;
            direction = x >= y ? (delta.x < 0 ? "←" : "→") : (delta.y < 0 ? "↓" : "↑");
            return bounds.center + delta / limit;
        }
    }
}

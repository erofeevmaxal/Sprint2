using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private static readonly Color Held = new Color32(143, 226, 255, 255);
        private static readonly Color Accepted = new Color32(176, 249, 135, 255);
        private static readonly Color Navy = new Color32(11, 25, 50, 255);
        private GUIStyle cardTitle;
        private GUIStyle cardNumber;

        private void DrawProgramFeedback(Rect arena, Camera camera)
        {
            if (!carrying && (assignedProgram == null || appliedAt < 0)) return;

            EnsureCardStyles();
            PaintFeedback(arena, camera);
        }

        private void DrawLostTarget(Rect arena, Vector2 center, float age)
        {
            EnsureCardStyles();
            var tint = GUI.color;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((1.5f - age) * 4));
            DrawProgramCard(arena, center, "Потерял цель", "!", new Color(1, 0.28f, 0.31f),
                80 + age * 18, 1, 0);
            GUI.color = tint;
        }

        private void EnsureCardStyles()
        {
            if (cardTitle == null)
            {
                cardTitle = new GUIStyle(PriceLabel) { richText = false, fontSize = 14 };
                cardTitle.normal.textColor = Color.white;
                cardNumber = new GUIStyle(cardTitle) { fontSize = 16 };
                cardNumber.normal.textColor = Navy;
            }
        }

        private void PaintFeedback(Rect arena, Camera camera)
        {
            var matrix = GUI.matrix;
            var tint = GUI.color;
            if (carrying)
            {
                float age = Time.unscaledTime - pickupTime;
                bool locked = programTarget != Entity.Null;
                var center = locked ? RobotCenter(programTarget, arena, camera) : pointer;
                if (locked) TargetCorners(center, 31 + 2 * Mathf.Sin(age * 9), Accepted);
                float lift = 1 - Mathf.Exp(-age * 16) * Mathf.Cos(age * 24);
                DrawProgramCard(arena, center, Editor.ProgramName(draggingProgram), (draggingProgram + 1).ToString(),
                    locked ? Accepted : Held, locked ? 84 : 48, 0.78f + lift * 0.22f, tilt);
            }
            else if (world.EntityManager.Exists(assignedRobot))
            {
                float age = Time.unscaledTime - appliedAt;
                var center = RobotCenter(assignedRobot, arena, camera);
                if (age < 0.46f)
                {
                    float t = age / 0.46f;
                    GUI.color = new Color(1, 1, 1, 1 - t);
                    TargetCorners(center, 27 + 22 * t, Accepted);
                }
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01((1.2f - age) * 4));
                DrawProgramCard(arena, center, assignedName, null, Accepted, 81 + 16 * age, 1, 0);
            }
            GUI.matrix = matrix;
            GUI.color = tint;
        }

        private void DrawProgramCard(Rect arena, Vector2 center, string title, string number,
            Color accent, float lift, float scale, float angle)
        {
            var text = new GUIContent(title);
            float width = Mathf.Max(102, cardTitle.CalcSize(text).x + 56);
            float x = Mathf.Clamp(center.x - width / 2, arena.xMin + 10, arena.xMax - width - 10);
            float y = center.y - lift - 18;
            if (y < arena.yMin + 10) y = center.y + lift - 18;
            var card = new Rect(x, y, width, 36);

            GUIUtility.RotateAroundPivot(angle, card.center);
            GUIUtility.ScaleAroundPivot(Vector2.one * scale, card.center);
            Plate(new Rect(x, y + 5, width, 36), new Color(0.01f, 0.03f, 0.12f, 0.48f), 10);
            Plate(card, accent, 9);
            Plate(new Rect(x + 2, y + 2, width - 4, 32), number == "!" ? new Color(0.61f, 0.07f, 0.1f) : Navy, 7);
            var badge = new Rect(x + 5, y + 5, 28, 26);
            Plate(badge, accent, 5);
            GUI.Label(new Rect(x + 38, y, width - 44, 36), text, cardTitle);
            if (number != null) GUI.Label(badge, number, cardNumber);
            else
            {
                var joint = badge.center + new Vector2(-2, 5);
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(45, joint);
                Plate(new Rect(joint.x - 8, joint.y - 1.5f, 9, 3), Navy, 1);
                Plate(new Rect(joint.x - 1.5f, joint.y - 15, 3, 16), Navy, 1);
                GUI.matrix = matrix;
            }
        }

        private static void TargetCorners(Vector2 center, float radius, Color color)
        {
            for (int i = 0; i < 4; i++)
            {
                int dx = (i & 1) == 0 ? 1 : -1;
                int dy = (i & 2) == 0 ? 1 : -1;
                var corner = center + new Vector2(dx, dy) * radius;
                Plate(new Rect(corner.x - (dx > 0 ? 12 : 1), corner.y - 1.5f, 13, 3), color, 1);
                Plate(new Rect(corner.x - 1.5f, corner.y - (dy > 0 ? 12 : 1), 3, 13), color, 1);
            }
        }
    }
}

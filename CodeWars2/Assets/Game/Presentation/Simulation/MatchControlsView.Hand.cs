using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private Rect HandBounds(Rect arena, int count)
        {
            float ratio = 1f / count + 0.065f;
            float width = Mathf.Min(arena.width * 0.94f / (1 + ratio * 1.5f),
                336 * matchCanvas.scaleFactor, arena.height * 0.90f);
            float height = width * ratio;
            float x = Mathf.Max(arena.center.x - width / 2, arena.xMin + arena.width * 0.03f + height * 1.5f);
            return new Rect(x, arena.yMax - height - 5, width, height);
        }

        private static Rect HandCard(Rect hand, int index, int count)
        {
            float inset = hand.width * 0.014f;
            float slot = (hand.width - inset * 2) / count;
            return new Rect(hand.x + inset + index * slot, hand.y + inset, slot - inset * 0.6f, slot - inset);
        }

        private static void Plate(Rect area, Color color, float radius)
        {
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        }

        private static Color TeamColor => Multiplayer.LanSession.Client ?
            new Color(1, .32f, .37f) : new Color(.24f, .71f, 1);

        private void DrawPortrait(Rect rect, Texture2D portrait)
        {
            if (Multiplayer.LanSession.Client) Graphics.DrawTexture(rect, portrait, HudMaterial, 0);
            else GUI.DrawTexture(rect, portrait, ScaleMode.ScaleToFit);
        }

        private void DrawHandCard(Rect card, Texture2D portrait, int cost, bool available, int program, bool selected)
        {
            var edge = selected ? new Color(0.77f, 0.96f, 0.48f) : TeamColor;
            Plate(card, edge, card.width * 0.12f);
            var face = new Rect(card.x + 2, card.y + 2, card.width - 4, card.height - 4);
            Plate(face, Color.Lerp(Navy, TeamColor, .22f), card.width * 0.10f);
            float padding = card.width * 0.09f;
            DrawPortrait(new Rect(card.x + padding, card.y + padding, card.width - padding * 2,
                card.height - padding * 2), portrait);
            var price = new Rect(card.xMax - 23, card.yMax - 19, 22, 18);
            Plate(price, new Color(0.42f, 0.18f, 0.64f), 5);
            GUI.Label(price, cost.ToString(), PriceLabel);

            if (!available) Plate(card, new Color(0.05f, 0.07f, 0.12f, 0.62f), card.width * 0.12f);
            if (program >= 0)
            {
                var badge = new Rect(card.x + 1, card.y + 1, 21, 18);
                Plate(badge, new Color(0.16f, 0.61f, 0.32f), 5);
                GUI.Label(badge, (program + 1).ToString(), PriceLabel);
            }
        }

        private static GUIStyle priceLabel;
        private static GUIStyle PriceLabel => priceLabel ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            padding = new RectOffset()
        };

        private void DrawDraggedRobot(Rect arena, Camera camera, Unity.Entities.Entity prefab, float angle, Vector2 center)
        {
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, center);
            var portrait = Portraits[draggingRobot];
            float diameter = world.EntityManager.GetComponentData<Sprint2.Robots.RobotMotion>(prefab).Radius * 2;
            float pixels = diameter * arena.height / (2 * camera.orthographicSize);
            float half = pixels / 2;
            DrawPortrait(new Rect(center.x - half, center.y - half, pixels, pixels), portrait);
            // The body sprite faces local -Y. This marker points along the same axis as the projectile.
            Plate(new Rect(center.x - 2, center.y + half, 4, 13), TeamColor, 2);
            for (int row = 0; row < 7; row++)
            {
                float halfWidth = 7 - row;
                Plate(new Rect(center.x - halfWidth, center.y + half + 12 + row, halfWidth * 2, 1), TeamColor, 0);
            }
            GUI.matrix = matrix;
            DrawRotationHint();
        }

        private static void DrawHandTray(Rect hand, float fraction, float capacity, float otherFraction)
        {
            Plate(hand, Color.Lerp(Navy, TeamColor, .19f), hand.width * 0.025f);
            if (Multiplayer.LanSession.Active)
            {
                var team = new Rect(hand.center.x - 74, hand.yMin - 21, 148, 21);
                Plate(team, Color.Lerp(Navy, TeamColor, .48f), 5);
                GUI.Label(team, Multiplayer.LanSession.Client ? "ВЫ ЗА КРАСНЫХ" : "ВЫ ЗА СИНИХ", PriceLabel);
            }
            var track = new Rect(hand.x + hand.width * 0.035f, hand.yMax - hand.width * 0.055f,
                hand.width * 0.93f, hand.width * 0.032f);
            if (otherFraction >= 0)
            {
                track.height = (track.height - 1) / 2;
                DrawElixir(track, fraction, capacity, new Color(0.24f, 0.71f, 1));
                track.y += track.height + 1;
                DrawElixir(track, otherFraction, capacity, new Color(1, 0.35f, 0.42f));
                return;
            }
            DrawElixir(track, fraction, capacity, TeamColor);
        }

        private static void DrawElixir(Rect track, float fraction, float capacity, Color color)
        {
            Plate(track, new Color(0.22f, 0.14f, 0.34f), track.height / 2);
            var fill = track;
            fill.width *= Mathf.Clamp01(fraction);
            if (fill.width > 0)
            {
                Plate(fill, color, track.height / 2);
                fill.height *= 0.35f;
                Plate(fill, Color.Lerp(color, Color.white, 0.5f), fill.height / 2);
            }

            for (int i = 1; i < capacity; i++)
                Plate(new Rect(track.x + track.width * i / capacity, track.y, 1, track.height),
                    new Color(0.12f, 0.08f, 0.22f, 0.7f), 0);
        }
    }
}

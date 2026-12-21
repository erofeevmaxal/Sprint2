using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private const float WarningDuration = 1.2f;
        private int warningCard = -1;
        private int warningCost;
        private float warningStart;

        private void StartElixirWarning(int card, int cost)
        {
            warningCard = card;
            warningCost = cost;
            warningStart = Time.unscaledTime;
        }

        private Color WarningColor
        {
            get
            {
                float progress = (Time.unscaledTime - warningStart) / WarningDuration;
                float pulse = Mathf.Cos(progress * 3 * Mathf.PI);
                return new Color(1f, 0.12f, 0.16f, pulse * pulse * Mathf.Clamp01((1 - progress) * 6));
            }
        }

        private void DrawWarningFrame(Rect card)
        {
            GUI.DrawTexture(card, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                WarningColor, 3f, card.width * 0.12f);
        }

        private void DrawMissingElixir(Rect track, float currentX, float capacity)
        {
            float targetX = track.x + track.width * Mathf.Clamp01(warningCost / capacity);
            var color = WarningColor;
            Plate(new Rect(targetX - 2, track.y - 1, 3, track.height + 2), color, 1);
            color.a *= 0.65f;
            Plate(new Rect(currentX, track.y, targetX - currentX, track.height), color, 1);
        }
    }
}

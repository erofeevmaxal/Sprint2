using Sprint2.Presentation.Audio;
using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private static Rect VolumeButton(Rect row, bool up) =>
            new Rect(up ? row.xMax - 36 : row.x, row.y, 36, 36);

        private void AdjustVolume(SoundLevels level, float offset, Vector2 at)
        {
            var row = MenuRow(offset);
            if (VolumeButton(row, false).Contains(at)) level.Adjust(-1);
            else if (VolumeButton(row, true).Contains(at)) level.Adjust(1);
            else return;

            sounds.ApplyVolume();
            sounds.ClickButton();
        }

        private static void DrawVolume(SoundLevels level, float offset)
        {
            var row = MenuRow(offset);
            GUI.Label(row, level.Caption, PriceLabel);
            DrawButton(VolumeButton(row, false), "−");
            DrawButton(VolumeButton(row, true), "+");

            static void DrawButton(Rect rect, string text)
            {
                Plate(rect, new Color(.09f, .38f, .46f), 7);
                GUI.Label(rect, text, PriceLabel);
            }
        }
    }
}

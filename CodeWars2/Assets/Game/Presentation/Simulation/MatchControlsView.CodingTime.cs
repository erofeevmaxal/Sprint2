using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        public Font CodingFont;
        private static readonly Color Amber = new Color32(255, 195, 43, 255);

        private void DrawCodingTime(Rect arena)
        {
            var bar = new Rect(arena.center.x - 102, arena.y + 64, 204, 32);
            Plate(bar, Navy, 6);
            int seconds = Mathf.CeilToInt(coding.Remaining);
            GUI.Label(bar, $"CODING TIME    {seconds / 60:00}:{seconds % 60:00}", PriceLabel);
            Plate(new Rect(bar.x + 5, bar.yMax - 4, (bar.width - 10) * coding.Remaining / coding.Window.Seconds, 2), Amber, 1);

            var window = coding.Window;
            float age = (float)coding.Age;
            int count = coding.Count;
            float duration = count < 0 ? window.TitleHold :
                count == 0 ? window.FightSeconds : window.CountStep;
            if (count >= 0) age -= window.Seconds + (3 - count) * window.CountStep;
            if (age >= duration) return;

            string title = count < 0 ? "CODING TIME" : count == 0 ? "FIGHT!" : count.ToString();
            DrawHeadline(arena, title, age, duration, count < 0 ? 700 : count == 0 ? 408 : 154);
        }
    }
}

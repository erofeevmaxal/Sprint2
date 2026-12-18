using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private GUIStyle headline;
        private static readonly Color Amber = new Color32(255, 195, 43, 255);

        private void DrawCodingTime(Rect arena)
        {
            Graphics.DrawTexture(arena, Texture2D.whiteTexture, HudMaterial, 1);
            var bar = new Rect(arena.center.x - 102, arena.y + 64, 204, 32);
            Plate(bar, Navy, 6);
            int seconds = Mathf.CeilToInt(coding.Remaining);
            GUI.Label(bar, $"CODING TIME    {seconds / 60:00}:{seconds % 60:00}", PriceLabel);
            Plate(new Rect(bar.x + 5, bar.yMax - 4, (bar.width - 10) * coding.Remaining / coding.Window.Seconds, 2), Amber, 1);

            var window = coding.Window;
            float age = (float)coding.Age;
            int count = coding.Count;
            float duration = count < 0 ? window.LetterStep * 10 + window.TitleHold :
                count == 0 ? window.FightSeconds : window.CountStep;
            if (count >= 0) age -= window.Seconds + (3 - count) * window.CountStep;
            if (age >= duration) return;

            string title = count < 0 ? "CODING TIME" : count == 0 ? "FIGHT!" : count.ToString();
            headline ??= new GUIStyle(PriceLabel) { fontStyle = FontStyle.BoldAndItalic };
            float size = Mathf.Min(arena.width / (count < 0 ? 8.8f : count == 0 ? 5.2f : 2),
                arena.height * (count < 0 ? 0.23f : 0.4f));
            headline.fontSize = Mathf.RoundToInt(size);
            var tint = GUI.color;
            var matrix = GUI.matrix;
            float opacity = Mathf.Clamp01((duration - age) / 0.21f);
            float width = headline.CalcSize(new GUIContent(title)).x;
            float x = arena.center.x - width * .5f;
            GUIUtility.RotateAroundPivot(-5, arena.center);
            var slant = GUI.matrix;
            GUI.color = new Color(1, 1, 1, opacity);
            float spread = Mathf.Min(arena.width * .93f, width + size * .65f) * Mathf.Clamp01(age * 6);
            Plate(new Rect(arena.center.x - spread / 2, arena.center.y - size * .46f, spread, size * 1.03f),
                new Color(.02f,.025f,.075f,.81f), 3);
            Plate(new Rect(arena.center.x - spread / 2, arena.center.y + size * .57f, spread, 4), Amber, 1);
            int index = 0;
            foreach (char letter in title)
            {
                string text = letter.ToString();
                float advance = headline.CalcSize(new GUIContent(text)).x;
                float t = age - (count < 0 ? index * window.LetterStep : 0);
                if (t < 0) break;
                if (letter != ' ')
                {
                    var center = new Vector2(x + advance / 2, arena.center.y);
                    float scale = 1 + .68f * Mathf.Exp(-15 * t) * Mathf.Cos(25 * t);
                    GUIUtility.ScaleAroundPivot(Vector2.one * scale, center);
                    var rect = new Rect(center.x - size, center.y - size, size * 2, size * 2);
                    for (int layer = 6; layer >= 0; layer--)
                    {
                        var face = rect;
                        face.position += new Vector2(-.008f, .019f) * (size * layer);
                        headline.normal.textColor = layer == 0 ? Color.Lerp(Color.white, Amber, Mathf.Clamp01(t * 5)) :
                            layer == 6 ? Color.black : Color.Lerp(new Color(.96f,.24f,.06f), new Color(.34f,.03f,.13f), layer / 5f);
                        GUI.Label(face, text, headline);
                    }
                    GUI.matrix = slant;
                    index++;
                }
                x += advance;
            }
            GUI.matrix = matrix;
            GUI.color = tint;
        }
    }
}

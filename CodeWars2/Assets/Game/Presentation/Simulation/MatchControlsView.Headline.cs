using UnityEngine;

namespace Sprint2.Presentation.Simulation
{
    public sealed partial class MatchControlsView
    {
        private const float ObjectiveDuration = 3f;
        private const string ObjectiveTitle = "УНИЧТОЖЬ БАЗУ\nПРОТИВНИКА";
        private float objectiveAge = ObjectiveDuration;
        private GUIStyle headline;

        private void DrawHeadline(Rect arena, string title, float age, float duration,
            float width, float height = 130, float fontSize = 88)
        {
            headline ??= new GUIStyle(PriceLabel) { font = CodingFont, fontStyle = FontStyle.Normal };
            headline.normal.textColor = headline.hover.textColor = Amber;
            float scale = Mathf.Min(arena.width / 1000f, arena.height / 500f);
            headline.fontSize = Mathf.RoundToInt(fontSize * scale);

            float progress = age / duration;
            float alpha = Mathf.Clamp01(Mathf.Min(progress / .06f, (1 - progress) / .09f));
            var tint = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            Plate(arena, new Color32(6, 16, 29, 94), 0);

            width *= scale;
            height *= scale;
            var panel = new Rect(arena.center.x - width / 2, arena.center.y - height / 2, width, height);
            Plate(panel, new Color32(52, 68, 90, 255), 14 * scale);
            Plate(new Rect(panel.x + 1, panel.y + 1, width - 2, panel.height - 2),
                new Color32(11, 20, 35, 255), 13 * scale);
            GUI.Label(panel, title, headline);
            GUI.color = tint;
        }
    }
}

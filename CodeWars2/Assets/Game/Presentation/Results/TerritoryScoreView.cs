using Sprint2.Match;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Results
{
    public sealed class TerritoryScoreView : MonoBehaviour
    {
        public RectTransform BlueFill;
        public RectTransform RedFill;
        public RectTransform BlueChange;
        public RectTransform RedChange;
        public Text BlueLabel;
        public Text RedLabel;
        public Text Timer;

        private RoundResult last;
        private float oldBlue, oldRed;
        private float changedAt;
        private int lastSecond = -1;
        private World world;
        private EntityQuery match;

        private void LateUpdate()
        {
            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(Mathf.Min(600, ((RectTransform)rect.parent).rect.width - 24), 92);

            var current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated) return;
            if (world != current)
            {
                Disconnect();
                world = current;
                match = world.EntityManager.CreateEntityQuery(typeof(RoundResult), typeof(RoundClock));
            }
            if (match.IsEmptyIgnoreFilter) return;
            Display(match.GetSingleton<RoundResult>(), match.GetSingleton<RoundClock>().Remaining);
        }

        public void Display(RoundResult score, float remaining)
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0, remaining));
            if (lastSecond != seconds)
                Timer.text = $"{seconds / 60:0}:{seconds % 60:00}";

            bool reset = last.TotalPoints == 0 || (last.Counted && !score.Counted) || seconds > lastSecond;
            lastSecond = seconds;
            if (reset || last.BlueCells != score.BlueCells || last.RedCells != score.RedCells ||
                last.TotalPoints != score.TotalPoints)
            {
                float total = Mathf.Max(1, score.TotalPoints);
                float blue = Mathf.Clamp01(score.BlueScore / total);
                float red = Mathf.Clamp01(score.RedScore / total);
                oldBlue = reset ? blue : BlueFill.anchorMax.x;
                oldRed = reset ? red : 1 - RedFill.anchorMin.x;
                changedAt = Time.unscaledTime;
                BlueFill.anchorMax = new Vector2(blue, 1);
                RedFill.anchorMin = new Vector2(1 - red, 0);

                int lead = score.BlueScore - score.RedScore;
                BlueLabel.text = $"СИНИЕ  {blue * 100:0.#}%" + (lead > 0 ? $"  +{lead}" : "");
                RedLabel.text = (lead < 0 ? $"+{-lead}  " : "") + $"{red * 100:0.#}%  КРАСНЫЕ";
            }
            last = score;
            float age = Time.unscaledTime - changedAt;
            float progress = Mathf.SmoothStep(0, 1, (age - 0.22f) / 0.78f);
            Sweep(BlueChange, oldBlue, BlueFill.anchorMax.x, progress);
            Sweep(RedChange, 1 - oldRed, RedFill.anchorMin.x, progress);
        }

        private static void Sweep(RectTransform band, float previous, float current, float progress)
        {
            float edge = Mathf.Lerp(previous, current, progress);
            band.anchorMin = new Vector2(Mathf.Min(edge, current), 0);
            band.anchorMax = new Vector2(Mathf.Max(edge, current), 1);
        }

        private void OnDestroy() => Disconnect();

        private void Disconnect()
        {
            if (world != null && world.IsCreated) match.Dispose();
            world = null;
        }
    }
}

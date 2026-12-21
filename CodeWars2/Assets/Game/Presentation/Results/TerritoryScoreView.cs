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
        public Text Timer;

        private RoundResult last;
        private float oldBlue, oldRed;
        private float changedAt;
        private int lastSecond = -1;
        private int lastCodingSecond = -1;
        private World world;
        private EntityQuery match;

        private void LateUpdate()
        {
            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(Mathf.Min(600, ((RectTransform)rect.parent).rect.width - 24), 56);

            var current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated) return;
            if (world != current)
            {
                Disconnect();
                world = current;
                match = world.EntityManager.CreateEntityQuery(typeof(RoundResult), typeof(RoundClock),
                    typeof(MatchState), ComponentType.ReadOnly<CodingWindow>());
            }
            if (match.IsEmptyIgnoreFilter) return;
            var clock = match.GetSingleton<RoundClock>();
            int next = match.GetSingleton<MatchState>().Running
                ? NextCodingSeconds(clock, match.GetSingletonBuffer<CodingWindow>(true)) : -1;
            Display(match.GetSingleton<RoundResult>(), clock.Remaining, next);
        }

        private static int NextCodingSeconds(RoundClock clock, DynamicBuffer<CodingWindow> windows)
        {
            int index = clock.Coding.Next;
            if (SoloSession.ControlsBothTeams || Training.TrainingSession.Active || clock.Coding.Active ||
                index >= windows.Length || windows[index].At >= clock.Duration) return -1;

            return Mathf.Max(0, Mathf.CeilToInt((float)(windows[index].At - clock.Elapsed)));
        }

        public void Display(RoundResult score, float remaining, int codingSeconds = -1)
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0, remaining));
            if (lastSecond != seconds || lastCodingSecond != codingSeconds)
            {
                Timer.text = $"{seconds / 60:0}:{seconds % 60:00}";
                if (codingSeconds >= 0)
                    Timer.text += $"    <color=#FFC32B>До Coding Time  {codingSeconds / 60:0}:{codingSeconds % 60:00}</color>";
                lastCodingSecond = codingSeconds;
            }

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

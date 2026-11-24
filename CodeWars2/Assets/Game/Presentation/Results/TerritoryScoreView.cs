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
        public Text BlueLabel;
        public Text RedLabel;
        public Text Timer;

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
            float total = Mathf.Max(1, score.TotalPoints);
            float blue = Mathf.Clamp01(score.BlueScore / total);
            float red = Mathf.Clamp01(score.RedScore / total);
            BlueFill.anchorMax = new Vector2(blue, 1);
            RedFill.anchorMin = new Vector2(1 - red, 0);
            BlueLabel.text = $"СИНИЕ  {blue * 100:0.#}%";
            RedLabel.text = $"{red * 100:0.#}%  КРАСНЫЕ";
            int seconds = Mathf.CeilToInt(Mathf.Max(0, remaining));
            Timer.text = $"{seconds / 60:0}:{seconds % 60:00}";
        }

        private void OnDestroy() => Disconnect();

        private void Disconnect()
        {
            if (world != null && world.IsCreated) match.Dispose();
            world = null;
        }
    }
}

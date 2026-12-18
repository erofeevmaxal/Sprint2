using Sprint2.Match;
using Sprint2.Presentation.Audio;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Results
{
    public sealed class RoundResultsView : MonoBehaviour
    {
        public GameObject Panel;
        public Image Accent;
        public Image Emblem;
        public Text Heading;
        public Text BlueCount;
        public Text RedCount;
        public Text Detail;

        private World world;
        private EntityQuery query;
        private float advanceAt;
        private bool shown;

        private void Update()
        {
            var current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated) return;
            if (world != current)
            {
                Disconnect();
                world = current;
                query = world.EntityManager.CreateEntityQuery(typeof(MatchState), typeof(RoundResult));
                shown = false;
            }
            if (query.IsEmptyIgnoreFilter) return;

            var result = query.GetSingleton<RoundResult>();
            if (!result.Counted)
            {
                shown = false;
                Panel.SetActive(false);
                return;
            }

            var entity = query.GetSingletonEntity();
            if (!shown)
            {
                Show(result);
                var player = world.EntityManager.GetComponentData<LocalMatchSettings>(entity).Player;
                GetComponentInParent<MatchSounds>()?.PlayResult(result.Winner, player);
                advanceAt = Time.unscaledTime + 1.5f;
                shown = true;
            }

            if (Multiplayer.LanSession.Client || Time.unscaledTime < advanceAt) return;
            var state = world.EntityManager.GetComponentData<MatchState>(entity);
            if (state.NextRoundRequested) return;
            state.NextRoundRequested = true;
            world.EntityManager.SetComponentData(entity, state);
        }

        private void Show(RoundResult result)
        {
            BlueCount.text = result.BlueScore.ToString();
            RedCount.text = result.RedScore.ToString();
            Heading.text = result.Winner == 0 ? "НИЧЬЯ"
                : result.Winner > 0 ? "ПОБЕДА СИНИХ" : "ПОБЕДА КРАСНЫХ";
            Color team = result.Winner == 0 ? Color.white : result.Winner > 0 ? BlueCount.color : RedCount.color;
            Accent.color = Heading.color = team;
            Emblem.color = result.Winner < 0 ? new Color(1, 0.62f, 0.65f) : Color.white;
            Detail.text = result.BlueBaseDestroyed && result.RedBaseDestroyed ? "Обе базы уничтожены"
                : result.BlueBaseDestroyed ? "Синяя база уничтожена"
                : result.RedBaseDestroyed ? "Красная база уничтожена"
                : result.Winner == 0 ? "Команды захватили поровну клеток" : "Победа по захваченной территории";
            Panel.SetActive(true);
        }

        private void OnDestroy() => Disconnect();

        private void Disconnect()
        {
            if (world != null && world.IsCreated) query.Dispose();
            world = null;
        }
    }
}

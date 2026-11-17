using System.Collections.Generic;
using Sprint2.Match;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Robots
{
    public sealed class RoundRobotViews : MonoBehaviour
    {
        public RobotEntityView RobotPrefab;
        private readonly List<RobotEntityView> added = new();
        private World world;
        private int count = 2;
        private RobotEntityView[] initial;

        private void Awake() => initial = GetComponentsInChildren<RobotEntityView>(true);

        private void Update()
        {
            var current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated) return;
            if (world != current)
            {
                foreach (var view in added) Destroy(view.gameObject);
                added.Clear();
                count = 2;
                world = current;
            }
            using var query = world.EntityManager.CreateEntityQuery(typeof(MatchState));
            if (!query.TryGetSingleton<MatchState>(out var state)) return;
            foreach (var view in initial)
                view.gameObject.SetActive(view.Slot < state.RobotsPerPlayer);
            while (count < state.RobotsPerPlayer)
            {
                for (int player = 0; player < 2; player++)
                {
                    var view = Instantiate(RobotPrefab, transform);
                    view.Player = player;
                    view.Slot = count;
                    view.name = $"Robot-{player}-{count}";
                    added.Add(view);
                }
                count++;
            }
        }
    }
}

using Unity.Entities;
using UnityEngine;

namespace Sprint2.Match
{
    public sealed class MatchAuthoring : MonoBehaviour
    {
        public bool Solo = true;
        public GameObject RoundRobotPrefab;
        public GameObject Tank;
        public GameObject Big;
        public GameObject Spray;
        public GameObject Push;
        [Min(8)] public float MaxElixir = 10;
        [Min(0)] public float ElixirPerSecond = 1;
        [Min(0)] public float InitialElixir = 5;
        [Range(0, 1)] public int LocalPlayer;
        [Min(0.01f)] public float RoundDurationSeconds = 120;

        private sealed class MatchBaker : Baker<MatchAuthoring>
        {
            public override void Bake(MatchAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new MatchState { RoundNumber = 1 });
                AddComponent(entity, new RoundRoster
                {
                    RobotPrefab = GetEntity(authoring.RoundRobotPrefab, TransformUsageFlags.Dynamic),
                    MaxElixir = authoring.MaxElixir,
                    ElixirPerSecond = authoring.ElixirPerSecond,
                    InitialElixir = Mathf.Min(authoring.InitialElixir, authoring.MaxElixir)
                });
                var roster = AddBuffer<RobotRosterEntry>(entity);
                AddRobot(roster, authoring.RoundRobotPrefab, 3);
                AddRobot(roster, authoring.Tank, 6);
                AddRobot(roster, authoring.Big, 8);
                AddRobot(roster, authoring.Spray, 4);
                AddRobot(roster, authoring.Push, 3);
                var deployment = AddBuffer<PlayerDeployment>(entity);
                for (int player = 0; player < 2; player++)
                    deployment.Add(new PlayerDeployment { Elixir = Mathf.Min(authoring.InitialElixir, authoring.MaxElixir) });
                AddComponent(entity, new LocalMatchSettings
                {
                    Player = authoring.LocalPlayer,
                    OpponentStartsReady = authoring.Solo
                });
                AddComponent(entity, new RoundClock
                {
                    Duration = authoring.RoundDurationSeconds,
                    Remaining = authoring.RoundDurationSeconds
                });
                AddComponent<RoundResult>(entity);
                AddBuffer<ScoredCell>(entity);
            }

            private void AddRobot(DynamicBuffer<RobotRosterEntry> roster, GameObject prefab, int cost)
            {
                roster.Add(new RobotRosterEntry
                {
                    Prefab = prefab == null ? Entity.Null : GetEntity(prefab, TransformUsageFlags.Dynamic),
                    Cost = cost
                });
            }
        }
    }
}

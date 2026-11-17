using Unity.Entities;
using UnityEngine;

namespace Sprint2.Match
{
    public sealed class MatchAuthoring : MonoBehaviour
    {
        public bool Solo = true;
        public GameObject RoundRobotPrefab;
        [Range(0, 1)] public int LocalPlayer;
        [Min(0.01f)] public float RoundDurationSeconds = 120;
        [Min(0)] public float RequestCooldownSeconds = 5;

        private sealed class MatchBaker : Baker<MatchAuthoring>
        {
            public override void Bake(MatchAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new MatchState
                {
                    RoundNumber = 1,
                    RobotsPerPlayer = 2,
                    RequestCooldownSeconds = authoring.RequestCooldownSeconds
                });
                AddComponent(entity, new RoundRoster
                {
                    RobotPrefab = GetEntity(authoring.RoundRobotPrefab, TransformUsageFlags.Dynamic)
                });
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
        }
    }
}

using Unity.Entities;
using UnityEngine;

namespace Sprint2.Match
{
    public sealed class MatchAuthoring : MonoBehaviour
    {
        public bool Solo = true;
        [Range(0, 1)] public int LocalPlayer;
        [Min(0.01f)] public float RoundDurationSeconds = 120;

        private sealed class MatchBaker : Baker<MatchAuthoring>
        {
            public override void Bake(MatchAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new MatchState
                {
                    Solo = authoring.Solo,
                    LocalPlayer = authoring.LocalPlayer,
                    PlayerOneReady = authoring.Solo && authoring.LocalPlayer != 0,
                    PlayerTwoReady = authoring.Solo && authoring.LocalPlayer != 1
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

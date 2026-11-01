using Unity.Entities;
using UnityEngine;

namespace Sprint2.Match
{
    public sealed class MatchAuthoring : MonoBehaviour
    {
        public bool Solo = true;
        [Range(0, 1)] public int LocalPlayer;

        private sealed class MatchBaker : Baker<MatchAuthoring>
        {
            public override void Bake(MatchAuthoring authoring)
            {
                AddComponent(GetEntity(TransformUsageFlags.None), new MatchState
                {
                    Solo = authoring.Solo,
                    LocalPlayer = authoring.LocalPlayer,
                    PlayerOneReady = authoring.Solo && authoring.LocalPlayer != 0,
                    PlayerTwoReady = authoring.Solo && authoring.LocalPlayer != 1
                });
            }
        }
    }
}

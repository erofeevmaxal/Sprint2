using Unity.Entities;
using UnityEngine;
using Sprint2.Lobby;
using Sprint2.Match;
using Sprint2.Practice;

namespace Sprint2.Board
{
    public sealed class BoardAuthoring : MonoBehaviour
    {
        public GameObject PlayerPrefab;
        public float TileStep = 1.15f;
        public float Speed = 1.8f;

        private sealed class Baker : Baker<BoardAuthoring>
        {
            public override void Bake(BoardAuthoring authoring)
            {
                AddComponent<LobbyState>(GetEntity(TransformUsageFlags.None));
                AddComponent<MatchState>(GetEntity(TransformUsageFlags.None));
                AddComponent<PracticeOpponent>(GetEntity(TransformUsageFlags.None));
                AddComponent(GetEntity(TransformUsageFlags.None), new BoardSettings
                {
                    PlayerPrefab = GetEntity(authoring.PlayerPrefab, TransformUsageFlags.Dynamic),
                    TileStep = authoring.TileStep,
                    Speed = authoring.Speed
                });
            }
        }
    }
}

using Unity.Entities;
using UnityEngine;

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

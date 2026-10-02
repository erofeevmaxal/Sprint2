using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Players
{
    public sealed class PlayerAuthoring : MonoBehaviour
    {
        private sealed class Baker : Baker<PlayerAuthoring>
        {
            public override void Bake(PlayerAuthoring authoring)
            {
                Entity entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent<SquarePatrol>(entity);
                AddComponent(entity, new PlayerColor { Value = new float4(1f, 0.7f, 0.2f, 1f) });
            }
        }
    }
}

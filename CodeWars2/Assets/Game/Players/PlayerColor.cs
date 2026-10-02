using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using Unity.Rendering;

namespace Sprint2.Players
{
    [MaterialProperty("_BaseColor")]
    public struct PlayerColor : IComponentData
    {
        [GhostField] public float4 Value;
    }
}

using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using UnityEngine;
using Sprint2.WorldObjects.Walls;

namespace Sprint2.Presentation.Affiliation
{
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class ColorMaterialAuthoring : MonoBehaviour
    {
        private sealed class ColorMaterialBaker : Baker<ColorMaterialAuthoring>
        {
            public override void Bake(ColorMaterialAuthoring authoring)
            {
                var wall = GetComponent<WallAuthoring>();
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new URPMaterialPropertyBaseColor
                {
                    Value = wall == null ? new float4(1) : ColorMaterialPalette.Get(wall.Color, true)
                });
            }
        }
    }
}

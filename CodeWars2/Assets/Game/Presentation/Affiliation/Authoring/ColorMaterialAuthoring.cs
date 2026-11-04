using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using UnityEngine;

namespace Sprint2.Presentation.Affiliation
{
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class ColorMaterialAuthoring : MonoBehaviour
    {
        private sealed class ColorMaterialBaker : Baker<ColorMaterialAuthoring>
        {
            public override void Bake(ColorMaterialAuthoring authoring)
            {
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new URPMaterialPropertyBaseColor
                {
                    Value = new float4(1)
                });
            }
        }
    }
}

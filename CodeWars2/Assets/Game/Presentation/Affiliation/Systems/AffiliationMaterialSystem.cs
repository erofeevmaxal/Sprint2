using Sprint2.Affiliation;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;

namespace Sprint2.Presentation.Affiliation
{
    [DisableAutoCreation]
    public partial class AffiliationMaterialSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            foreach (var (affiliation, material) in SystemAPI.Query<RefRO<ColorAffiliation>, RefRW<URPMaterialPropertyBaseColor>>())
            {
                material.ValueRW.Value = affiliation.ValueRO.Color switch
                {
                    AffiliationColor.Blue => new float4(0.45f, 0.53f, 0.9f, 1),
                    AffiliationColor.Red => new float4(0.83f, 0.37f, 0.41f, 1),
                    _ => new float4(0.5f, 0.6f, 0.73f, 1)
                };
            }
        }
    }
}

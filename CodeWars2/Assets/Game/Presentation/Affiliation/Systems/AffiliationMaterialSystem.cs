using Sprint2.Affiliation;
using Sprint2.WorldObjects.Walls;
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
            foreach (var (affiliation, material) in SystemAPI.Query<RefRO<ColorAffiliation>,
                         RefRW<URPMaterialPropertyBaseColor>>().WithNone<WallPaint>()
                         .WithChangeFilter<ColorAffiliation>())
                material.ValueRW.Value = ColorMaterialPalette.Get(affiliation.ValueRO.Color, false);

            foreach (var (paint, material) in SystemAPI.Query<RefRO<WallPaint>, RefRW<URPMaterialPropertyBaseColor>>()
                         .WithChangeFilter<WallPaint>())
            {
                var charge = paint.ValueRO;
                float fill = math.saturate((charge.Blue + charge.Red) / (float)math.max(1, charge.Capacity));
                var tint = charge.Blue > 0 ? new float4(0.1f, 0.48f, 1, 1) : new float4(1, 0.16f, 0.21f, 1);
                material.ValueRW.Value = math.lerp(new float4(0.75f, 0.78f, 0.84f, 1), tint,
                    fill > 0 ? 0.45f + 0.55f * fill : 0);
            }
        }
    }
}

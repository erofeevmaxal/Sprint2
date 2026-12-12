using Sprint2.Affiliation;
using Sprint2.WorldObjects.Walls;
using Unity.Entities;
using Unity.Rendering;

namespace Sprint2.Presentation.Affiliation
{
    [DisableAutoCreation]
    public partial class AffiliationMaterialSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            foreach (var (affiliation, material, entity) in SystemAPI.Query<RefRO<ColorAffiliation>,
                         RefRW<URPMaterialPropertyBaseColor>>().WithChangeFilter<ColorAffiliation>().WithEntityAccess())
            {
                var color = affiliation.ValueRO.Color;
                bool grayNeutral = color == AffiliationColor.Neutral && EntityManager.HasComponent<Wall>(entity);
                material.ValueRW.Value = ColorMaterialPalette.Get(color, grayNeutral);
            }
        }
    }
}

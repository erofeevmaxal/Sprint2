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
            foreach (var (affiliation, material, entity) in SystemAPI.Query<RefRO<ColorAffiliation>, RefRW<URPMaterialPropertyBaseColor>>().WithEntityAccess())
            {
                material.ValueRW.Value = ColorMaterialPalette.Get(affiliation.ValueRO.Color, EntityManager.HasComponent<Wall>(entity));
            }
        }
    }
}

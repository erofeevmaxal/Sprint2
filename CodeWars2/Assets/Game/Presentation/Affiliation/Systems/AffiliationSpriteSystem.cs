using Sprint2.Affiliation;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Affiliation
{
    [DisableAutoCreation]
    public partial class AffiliationSpriteSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            foreach (var (sprites, renderer) in SystemAPI.Query<RefRO<ColorSpriteSet>,
                         SystemAPI.ManagedAPI.UnityEngineComponent<SpriteRenderer>>())
            {
                var affiliation = SystemAPI.GetComponent<ColorAffiliation>(sprites.ValueRO.ColorSource);
                Sprite sprite = affiliation.Color switch
                {
                    AffiliationColor.Blue => sprites.ValueRO.Blue.Value,
                    AffiliationColor.Red => sprites.ValueRO.Red.Value,
                    _ => sprites.ValueRO.Neutral.Value
                };
                if (renderer.Value.sprite != sprite) renderer.Value.sprite = sprite;
            }
        }
    }
}

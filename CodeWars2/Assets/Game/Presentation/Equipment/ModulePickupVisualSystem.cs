using Sprint2.Equipment;
using Sprint2.Presentation.Arena;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Equipment
{
    [DisableAutoCreation]
    public partial class ModulePickupVisualSystem : SystemBase
    {
        private const float Duration = 0.34f;

        protected override void OnUpdate()
        {
            foreach (var (pickup, sprite) in SystemAPI.Query<RefRO<ModulePickup>,
                         SystemAPI.ManagedAPI.UnityEngineComponent<SpriteRenderer>>())
            {
                var renderer = sprite.Value;
                if (!pickup.ValueRO.Collected)
                {
                    if (pickup.ValueRO.CollectedAt > 0 &&
                        (!renderer.enabled || renderer.color.a < 1 || renderer.size != (Vector2)renderer.sprite.bounds.size))
                    {
                        var restored = renderer.color;
                        restored.a = 1;
                        renderer.color = restored;
                        renderer.size = renderer.sprite.bounds.size;
                        renderer.sortingLayerName = ArenaRenderOrder.Objects;
                        renderer.enabled = true;
                    }
                    continue;
                }
                if (!renderer.enabled) continue;
                renderer.sortingLayerName = ArenaRenderOrder.RaisedAbilities;

                float t = Mathf.Clamp01((float)(SystemAPI.Time.ElapsedTime - pickup.ValueRO.CollectedAt) / Duration);
                float pop = Mathf.Sin(Mathf.PI * t) * 0.38f;
                float shrink = Mathf.SmoothStep(0, 0.6f, Mathf.InverseLerp(0.35f, 1, t));
                renderer.size = (Vector2)renderer.sprite.bounds.size * (1 + pop - shrink);
                var color = renderer.color;
                color.a = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.15f, 1, t));
                renderer.color = color;
                renderer.enabled = t < 1;
            }
        }
    }
}

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Sprint2.WorldObjects.Cannon
{
    [DisableAutoCreation]
    public partial class CannonPaintCostPopupSystem : SystemBase
    {
        private const float Duration = 0.72f;
        private const float RiseSpeed = 1.5f;

        protected override void OnCreate() => RequireForUpdate<CannonPaintCostPopup>();

        protected override void OnUpdate()
        {
            float delta = SystemAPI.Time.DeltaTime;
            using var commands = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (popup, transform, label, entity) in
                     SystemAPI.Query<RefRW<CannonPaintCostPopup>, RefRW<LocalTransform>,
                         SystemAPI.ManagedAPI.UnityEngineComponent<TextMesh>>().WithEntityAccess())
            {
                ref var cost = ref popup.ValueRW;
                if (cost.Age == 0) label.Value.text = $"−{cost.Amount}";

                cost.Age += delta;
                if (cost.Age >= Duration)
                {
                    commands.DestroyEntity(entity);
                    continue;
                }

                transform.ValueRW.Position.y += RiseSpeed * delta;
                var color = label.Value.color;
                color.a = 1 - math.smoothstep(0.18f, Duration, cost.Age);
                label.Value.color = color;
            }

            commands.Playback(EntityManager);
        }
    }
}

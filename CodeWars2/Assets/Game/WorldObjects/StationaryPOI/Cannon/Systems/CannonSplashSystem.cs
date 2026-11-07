using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Cannon
{
    [DisableAutoCreation]
    public partial class CannonSplashSystem : SystemBase
    {
        protected override void OnCreate() => RequireForUpdate<CannonSplash>();

        protected override void OnUpdate()
        {
            float delta = SystemAPI.Time.DeltaTime;
            using var commands = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (splash, transform, entity) in
                     SystemAPI.Query<RefRW<CannonSplash>, RefRW<LocalTransform>>().WithEntityAccess())
            {
                ref var drop = ref splash.ValueRW;
                drop.TimeLeft -= delta;
                if (drop.TimeLeft <= 0)
                {
                    commands.DestroyEntity(entity);
                    continue;
                }

                float life = drop.TimeLeft / drop.Duration;
                transform.ValueRW.Position.xy += drop.Velocity * (delta * life);
                transform.ValueRW.Scale = drop.Size * math.sqrt(life);
            }

            commands.Playback(EntityManager);
        }
    }
}

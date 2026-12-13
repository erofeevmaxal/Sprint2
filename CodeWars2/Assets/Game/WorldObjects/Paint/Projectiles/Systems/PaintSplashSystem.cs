using Sprint2.Match;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Paint
{
    [DisableAutoCreation]
    public partial class PaintSplashSystem : SystemBase
    {
        protected override void OnCreate() => RequireForUpdate<PaintSplash>();

        protected override void OnUpdate()
        {
            float delta = SystemAPI.Time.DeltaTime;
            bool trackEvents = SystemAPI.TryGetSingletonRW<ArenaEvents>(out var events);
            using var commands = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (splash, transform, entity) in
                     SystemAPI.Query<RefRW<PaintSplash>, RefRW<LocalTransform>>().WithEntityAccess())
            {
                ref var drop = ref splash.ValueRW;
                if (trackEvents && drop.TimeLeft == drop.Duration)
                {
                    events.ValueRW.Splashes++;
                    trackEvents = false;
                }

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

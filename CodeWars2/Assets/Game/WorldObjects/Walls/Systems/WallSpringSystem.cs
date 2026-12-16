using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Walls
{
    [DisableAutoCreation]
    public partial class WallSpringSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0) return;

            foreach (var (spring, pose, visual, velocity) in SystemAPI.Query<RefRW<WallSpring>,
                         RefRO<LocalTransform>, RefRW<PostTransformMatrix>, RefRW<PhysicsVelocity>>())
            {
                var state = spring.ValueRO;
                if (state.Pusher == Entity.Null) continue;
                float age = (float)(SystemAPI.Time.ElapsedTime - state.Started);
                if (age >= WallSpring.Duration)
                {
                    visual.ValueRW.Value = state.RestShape;
                    spring.ValueRW = default;
                    continue;
                }

                visual.ValueRW.Value = Deform(state, pose.ValueRO.Rotation, age + dt);
                float distance = state.Distance * (Release(age + dt) - Release(age));
                velocity.ValueRW = new PhysicsVelocity { Linear = new float3(-state.Direction * (distance / dt), 0) };
                if (EntityManager.HasComponent<PhysicsVelocity>(state.Pusher))
                    EntityManager.SetComponentData(state.Pusher, velocity.ValueRO);
            }
        }

        private static float4x4 Deform(in WallSpring state, quaternion rotation, float time)
        {
            float amount = math.smoothstep(0, WallSpring.Compression, time) *
                (1 - math.smoothstep(WallSpring.Compression, 2 * WallSpring.Compression, time));
            if (amount <= 0) return state.RestShape;

            // Contract the local axes towards the contact point. The mesh keeps its baked scale
            // and cannot shear a rotated corner past the edge of the collider.
            float2 axis = math.rotate(math.inverse(rotation), new float3(state.Direction, 0)).xy;
            float2 strain = 0.14f * amount * axis * axis;
            var squeeze = float4x4.Scale(new float3(1 - strain, 1));
            squeeze.c3.xy = state.LocalContact * strain;
            return math.mul(squeeze, state.RestShape);
        }

        private static float Release(float time)
        {
            // Integrate a short impulse with speed proportional to t (1-t)^2.
            // Leave a stationary physics step before control returns to the pusher.
            const float settle = 1f / 30;
            float t = math.saturate((time - WallSpring.Compression) / (WallSpring.Duration - settle - WallSpring.Compression));
            return t * t * (6 + t * (3 * t - 8));
        }
    }
}

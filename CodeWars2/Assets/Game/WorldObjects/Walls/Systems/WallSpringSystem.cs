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
            foreach (var (spring, pose, visual, velocity) in SystemAPI.Query<RefRW<WallSpring>,
                         RefRO<LocalTransform>, RefRW<PostTransformMatrix>, RefRW<PhysicsVelocity>>())
            {
                var state = spring.ValueRO;
                if (state.Pusher == Entity.Null) continue;
                float age = (float)(SystemAPI.Time.ElapsedTime - state.Started);
                float dt = SystemAPI.Time.DeltaTime;

                // Only squash the mesh. The collider keeps both bodies on the playable side of the wall.
                var axis = math.rotate(math.inverse(pose.ValueRO.Rotation), new float3(state.Direction, 0));
                float amount = math.smoothstep(0, WallSpring.Compression, age) *
                    (1 - math.smoothstep(WallSpring.Compression, WallSpring.Compression + 0.1f, age));
                float3 scale = axis * (0.22f * amount);
                var matrix = float4x4.identity;
                matrix.c0.xyz -= scale * axis.x;
                matrix.c1.xyz -= scale * axis.y;
                visual.ValueRW.Value = matrix;

                float distance = state.Distance * (Release(age + dt) - Release(age));
                velocity.ValueRW = new PhysicsVelocity { Linear = new float3(-state.Direction * (distance / dt), 0) };
                if (age < WallSpring.Duration && EntityManager.HasComponent<PhysicsVelocity>(state.Pusher))
                    EntityManager.SetComponentData(state.Pusher, velocity.ValueRO);
                if (age >= WallSpring.Duration) spring.ValueRW = default;
            }
        }

        private static float Release(float time) => math.smoothstep(WallSpring.Compression, WallSpring.Duration, time);
    }
}

using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Robots
{
    [DisableAutoCreation]
    public partial class RobotPlanarMotionSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            foreach (var (pose, velocity, motion) in SystemAPI.Query<RefRW<LocalTransform>,
                         RefRW<PhysicsVelocity>, RefRO<RobotMotion>>())
            {
                pose.ValueRW.Position.z = 0;
                var speed = velocity.ValueRO.Linear.xy;
                // Keep impulsive motion below one radius per discrete collision step.
                float limit = motion.ValueRO.Radius * 0.8f / dt;
                if (math.lengthsq(speed) > limit * limit) speed = math.normalizesafe(speed) * limit;
                velocity.ValueRW.Linear = new float3(speed, 0);
            }
        }
    }
}

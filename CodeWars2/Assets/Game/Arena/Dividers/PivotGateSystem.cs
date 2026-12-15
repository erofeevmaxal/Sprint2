using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Arena
{
    [DisableAutoCreation]
    public partial class PivotGateSystem : SystemBase
    {
        private const float TurnSeconds = 0.75f;

        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            float limit = math.PIHALF * dt / TurnSeconds;

            foreach (var (gate, pose, velocity) in SystemAPI.Query<RefRW<PivotGate>,
                         RefRW<LocalTransform>, RefRW<PhysicsVelocity>>())
            {
                if (gate.ValueRO.RemainingAngle == 0)
                {
                    if (velocity.ValueRO.Angular.z == 0) continue;

                    velocity.ValueRW.Angular = float3.zero;
                    pose.ValueRW.Rotation = gate.ValueRO.Horizontal ? quaternion.RotateZ(math.PIHALF) : quaternion.identity;
                    continue;
                }

                float step = math.clamp(gate.ValueRO.RemainingAngle, -limit, limit);
                gate.ValueRW.RemainingAngle -= step;
                velocity.ValueRW.Angular.z = step / dt;
            }
        }
    }
}

using Sprint2.Robots;
using Sprint2.WorldObjects.Walls;
using Unity.Entities;
using Unity.Physics;

namespace Sprint2.Arena
{
    [DisableAutoCreation]
    public partial class ArenaSurfaceDampingSystem : SystemBase
    {
        protected override void OnCreate() => RequireForUpdate<ArenaSurface>();

        protected override void OnUpdate()
        {
            float linear = SystemAPI.GetSingleton<ArenaSurface>().LinearDamping;
            foreach (var damping in SystemAPI.Query<RefRW<PhysicsDamping>>()
                         .WithAll<PhysicsVelocity>().WithAny<RobotIdentity, Wall>())
            {
                if (damping.ValueRO.Linear != linear)
                    damping.ValueRW.Linear = linear;
            }
        }
    }
}

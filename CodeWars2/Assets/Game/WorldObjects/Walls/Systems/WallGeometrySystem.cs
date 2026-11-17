using Sprint2.Arena;
using Sprint2.Presentation.Arena;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Walls
{
    [DisableAutoCreation]
    public partial class WallGeometrySystem : SystemBase
    {
        protected override void OnUpdate()
        {
            foreach (var (pose, velocity, shape, footprint) in SystemAPI.Query<RefRW<LocalTransform>,
                         RefRW<PhysicsVelocity>, DynamicBuffer<WallShapeTriangle>, DynamicBuffer<ArenaWallTriangle>>())
            {
                pose.ValueRW.Position.z = ArenaRenderOrder.WallDepth;
                velocity.ValueRW.Linear.z = 0;
                velocity.ValueRW.Angular.x = 0;
                velocity.ValueRW.Angular.y = 0;
                var transform = pose.ValueRO.ToMatrix();
                var worldTriangles = footprint;
                for (int i = 0; i < shape.Length; i++)
                {
                    var triangle = shape[i];
                    worldTriangles[i] = new ArenaWallTriangle
                    {
                        A = math.transform(transform, new float3(triangle.A, 0)).xy,
                        B = math.transform(transform, new float3(triangle.B, 0)).xy,
                        C = math.transform(transform, new float3(triangle.C, 0)).xy
                    };
                }
            }
        }
    }
}

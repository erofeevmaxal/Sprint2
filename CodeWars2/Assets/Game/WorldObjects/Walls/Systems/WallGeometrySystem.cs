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
            var perimeter = Perimeter();
            foreach (var (pose, velocity, shape, footprint, entity) in SystemAPI.Query<RefRW<LocalTransform>,
                         RefRW<PhysicsVelocity>, DynamicBuffer<WallShapeTriangle>, DynamicBuffer<ArenaWallTriangle>>()
                         .WithEntityAccess())
            {
                pose.ValueRW.Position.z = ArenaRenderOrder.WallDepth;
                velocity.ValueRW.Linear.z = 0;
                velocity.ValueRW.Angular.x = 0;
                velocity.ValueRW.Angular.y = 0;
                if (perimeter.Collider.IsCreated && EntityManager.HasComponent<Wall>(entity))
                    KeepInside(perimeter, EntityManager.GetComponentData<PhysicsCollider>(entity),
                        ref pose.ValueRW, ref velocity.ValueRW);
                UpdateFootprint(pose.ValueRO, shape, footprint);
            }
        }

        internal static void UpdateFootprint(LocalTransform pose, DynamicBuffer<WallShapeTriangle> shape,
            DynamicBuffer<ArenaWallTriangle> footprint)
        {
            var transform = pose.ToMatrix();
            for (int i = 0; i < shape.Length; i++)
            {
                var triangle = shape[i];
                footprint[i] = new ArenaWallTriangle
                {
                    A = math.transform(transform, new float3(triangle.A, 0)).xy,
                    B = math.transform(transform, new float3(triangle.B, 0)).xy,
                    C = math.transform(transform, new float3(triangle.C, 0)).xy
                };
            }
        }

        private RigidBody Perimeter()
        {
            EntityManager.CompleteDependencyBeforeRO<PhysicsWorldSingleton>();
            if (!SystemAPI.TryGetSingleton<PhysicsWorldSingleton>(out var physics)) return default;
            foreach (var body in physics.CollisionWorld.StaticBodies)
                if (EntityManager.HasComponent<ArenaSurface>(body.Entity)) return body;
            return default;
        }

        private static void KeepInside(in RigidBody perimeter, PhysicsCollider collider,
            ref LocalTransform pose, ref PhysicsVelocity velocity)
        {
            // The solver allows a small overlap. Resolve the actual rotated hull before this
            // frame's painting and navigation read the footprint, including adjoining curves.
            var input = new ColliderDistanceInput(collider.Value, 0.001f,
                new RigidTransform(pose.Rotation, pose.Position), pose.Scale);
            for (int i = 0; i < 4; i++)
            {
                if (!perimeter.CalculateDistance(input, out var hit) || hit.Distance >= 0) break;
                float2 inward = math.normalizesafe(hit.SurfaceNormal.xy);
                pose.Position.xy += inward * (0.001f - hit.Distance);
                velocity.Linear.xy -= inward * math.min(0, math.dot(velocity.Linear.xy, inward));
                input.Transform.pos = pose.Position;
            }
        }
    }
}

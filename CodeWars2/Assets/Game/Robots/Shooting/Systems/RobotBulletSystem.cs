using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Match;
using Sprint2.WorldObjects;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.Robots.Shooting
{
    [DisableAutoCreation]
    public partial class RobotBulletSystem : SystemBase
    {
        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<PhysicsWorldSingleton>();
        }

        protected override void OnUpdate()
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            if (!match.Running && !match.Finished) return;
            EntityManager.CompleteDependencyBeforeRO<PhysicsWorldSingleton>();
            var physics = SystemAPI.GetSingleton<PhysicsWorldSingleton>();
            var walls = SystemAPI.GetBufferLookup<ArenaWallTriangle>(true);
            var objects = SystemAPI.GetComponentLookup<WorldObject>(true);
            var robots = SystemAPI.GetComponentLookup<RobotIdentity>(true);
            using var commands = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (bullet, pose, affiliation, entity) in
                     SystemAPI.Query<RefRW<RobotBullet>, RefRW<LocalTransform>, RefRO<ColorAffiliation>>().WithEntityAccess())
            {
                if (match.Finished)
                {
                    commands.DestroyEntity(entity);
                    continue;
                }

                float distance = math.min(bullet.ValueRO.Remaining, bullet.ValueRO.Speed * SystemAPI.Time.DeltaTime);
                var start = pose.ValueRO.Position.xy;
                var end = start + bullet.ValueRO.Direction * distance;
                var hit = new RobotBulletCollision
                {
                    Source = bullet.ValueRO.Source,
                    Walls = walls,
                    Objects = objects,
                    Robots = robots,
                    MaxFraction = 1
                };
                bool collided = physics.CastRay(new RaycastInput
                {
                    Start = new float3(start, 0),
                    End = new float3(end, 0),
                    Filter = CollisionFilter.Default
                }, ref hit);

                if (collided && EntityManager.HasComponent<WallPaint>(hit.Target))
                {
                    var paint = EntityManager.GetComponentData<WallPaint>(hit.Target);
                    var color = paint.Add(affiliation.ValueRO.Color);
                    EntityManager.SetComponentData(hit.Target, paint);
                    EntityManager.SetComponentData(hit.Target, new ColorAffiliation { Color = color });
                }

                bullet.ValueRW.Remaining -= distance;
                pose.ValueRW.Position.xy = end;
                if (collided || bullet.ValueRO.Remaining <= 0) commands.DestroyEntity(entity);
            }
            commands.Playback(EntityManager);
        }
    }
}

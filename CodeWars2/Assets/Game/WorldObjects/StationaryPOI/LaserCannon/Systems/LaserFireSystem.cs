using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.Robots;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.LaserCannon
{
    [DisableAutoCreation]
    public partial class LaserFireSystem : SystemBase
    {
        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<PhysicsWorldSingleton>();
        }

        protected override void OnUpdate()
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            float dt = SystemAPI.Time.DeltaTime;
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var (beam, entity) in SystemAPI.Query<RefRW<LaserBeam>>().WithEntityAccess())
            {
                beam.ValueRW.TimeLeft -= dt;
                if (beam.ValueRO.TimeLeft <= 0 || match.Finished) commands.DestroyEntity(entity);
            }

            if (match.Running)
            {
                EntityManager.CompleteDependencyBeforeRO<PhysicsWorldSingleton>();
                PaintTerritory field = null;
                foreach (var (launcher, pose, affiliation, source) in SystemAPI.Query<RefRW<LaserLauncher>,
                             RefRO<LocalTransform>, RefRO<ColorAffiliation>>().WithEntityAccess())
                {
                    launcher.ValueRW.Delay -= dt;
                    if (launcher.ValueRO.Delay > 0 || affiliation.ValueRO.Color == AffiliationColor.Neutral) continue;
                    if (!BuildingPaintSupply.Spend(EntityManager, pose.ValueRO.Position.xy, affiliation.ValueRO.Color,
                            launcher.ValueRO.PaintCost, ref field)) continue;

                    var direction = BuildingPaintSupply.Forward(pose.ValueRO.Rotation);
                    var start = pose.ValueRO.Position.xy;
                    var end = start + direction * launcher.ValueRO.Range;
                    var hit = new PaintProjectileCollision
                    {
                        Source = source,
                        Walls = SystemAPI.GetBufferLookup<ArenaWallTriangle>(true),
                        Objects = SystemAPI.GetComponentLookup<WorldObject>(true),
                        Robots = SystemAPI.GetComponentLookup<RobotIdentity>(true),
                        MaxFraction = 1
                    };
                    bool solid = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CastRay(new RaycastInput
                    {
                        Start = new float3(start, 0), End = new float3(end, 0), Filter = CollisionFilter.Default
                    }, ref hit);
                    var color = affiliation.ValueRO.Color == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
                    bool cellHit = PaintProjectileTrace.HitEnemy(field.Colors, color, start, end,
                        out var cell, out float fraction, true) && (!solid || fraction < hit.MaxFraction);
                    float travel = cellHit ? fraction : solid ? hit.MaxFraction : 1;
                    if (cellHit && field.CanPaint(cell, color)) field.Apply(cell, color);
                    else if (!cellHit && solid && EntityManager.HasComponent<WallPaint>(hit.Target))
                    {
                        var paint = EntityManager.GetComponentData<WallPaint>(hit.Target);
                        var owner = paint.Add(affiliation.ValueRO.Color);
                        EntityManager.SetComponentData(hit.Target, paint);
                        EntityManager.SetComponentData(hit.Target, new ColorAffiliation { Color = owner });
                    }

                    float length = math.max(0.01f, launcher.ValueRO.Range * travel - launcher.ValueRO.MuzzleDistance);
                    var beam = commands.Instantiate(launcher.ValueRO.BeamPrefab);
                    var midpoint = start + direction * (launcher.ValueRO.MuzzleDistance + length * 0.5f);
                    commands.SetComponent(beam, LocalTransform.FromPositionRotation(new float3(midpoint, -0.35f), pose.ValueRO.Rotation));
                    commands.SetComponent(beam, new PostTransformMatrix { Value = float4x4.Scale(new float3(0.09f, length, 0.09f)) });
                    commands.SetComponent(beam, new ColorAffiliation { Color = affiliation.ValueRO.Color });
                    launcher.ValueRW.Delay = launcher.ValueRO.Interval;
                }
            }
            commands.Playback(EntityManager);
        }
    }
}

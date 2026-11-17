using Sprint2.Affiliation;
using Sprint2.Match;
using Sprint2.WorldObjects.Paint;
using Sprint2.WorldObjects.Selection;
using Sprint2.WorldObjects.Walls;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Discs
{
    [DisableAutoCreation]
    public partial class DiscFireSystem : SystemBase
    {
        private int nextId = 1000000;

        protected override void OnCreate() => RequireForUpdate<MatchState>();

        protected override void OnUpdate()
        {
            if (!SystemAPI.GetSingleton<MatchState>().Running) return;
            PaintTerritory field = null;
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var (launcher, pose, affiliation) in SystemAPI.Query<RefRW<DiscLauncher>,
                         RefRO<LocalTransform>, RefRO<ColorAffiliation>>())
            {
                ref var gun = ref launcher.ValueRW;
                gun.Delay -= SystemAPI.Time.DeltaTime;
                if (gun.Delay > 0 || affiliation.ValueRO.Color == AffiliationColor.Neutral) continue;
                if (!BuildingPaintSupply.Spend(EntityManager, pose.ValueRO.Position.xy, affiliation.ValueRO.Color,
                        gun.PaintCost, ref field)) continue;

                var direction = BuildingPaintSupply.Forward(pose.ValueRO.Rotation);
                var prefabPose = EntityManager.GetComponentData<LocalTransform>(gun.FigurePrefab);
                var position = new float3(pose.ValueRO.Position.xy + direction * gun.MuzzleDistance, prefabPose.Position.z);
                var figure = commands.Instantiate(gun.FigurePrefab);
                commands.SetComponent(figure, LocalTransform.FromPositionRotationScale(position, pose.ValueRO.Rotation, prefabPose.Scale));
                commands.SetComponent(figure, new ColorAffiliation { Color = affiliation.ValueRO.Color });
                var paint = EntityManager.GetComponentData<WallPaint>(gun.FigurePrefab);
                paint.Blue = affiliation.ValueRO.Color == AffiliationColor.Blue ? paint.Capacity : 0;
                paint.Red = affiliation.ValueRO.Color == AffiliationColor.Red ? paint.Capacity : 0;
                commands.SetComponent(figure, paint);
                commands.SetComponent(figure, new ObjectReferenceId { Value = nextId++ });
                float inverseMass = EntityManager.GetComponentData<PhysicsMass>(gun.FigurePrefab).InverseMass;
                commands.SetComponent(figure, new PhysicsVelocity { Linear = new float3(direction * gun.Impulse * inverseMass, 0) });
                gun.Delay = gun.Interval;
            }
            commands.Playback(EntityManager);
        }
    }
}

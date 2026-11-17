using Sprint2.Affiliation;
using Sprint2.Arena.Cells;
using Sprint2.Match;
using Sprint2.WorldObjects.Paint;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Mortar
{
    [DisableAutoCreation]
    public partial class MortarFireSystem : SystemBase
    {
        private Random random = new Random(0x2c9a1e73);

        protected override void OnCreate() => RequireForUpdate<MatchState>();

        protected override void OnUpdate()
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            if (!match.Running && !match.Finished) return;
            PaintTerritory field = null;
            using var commands = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (shell, pose, affiliation, entity) in SystemAPI.Query<RefRW<MortarShell>,
                         RefRW<LocalTransform>, RefRO<ColorAffiliation>>().WithEntityAccess())
            {
                if (match.Finished)
                {
                    commands.DestroyEntity(entity);
                    continue;
                }

                ref var shot = ref shell.ValueRW;
                shot.Age += SystemAPI.Time.DeltaTime;
                float progress = math.saturate(shot.Age / shot.Duration);
                float height = 4 * progress * (1 - progress);
                // XY is the ground trajectory; the visible arc rises on screen and in depth.
                var ground = math.lerp(shot.Start, shot.Target, progress);
                pose.ValueRW.Position = new float3(ground + new float2(0, shot.ArcHeight * height), -0.35f - height);
                if (progress < 1) continue;

                field ??= new PaintTerritory(EntityManager);
                PaintArea(field, shot.Target, shot.Radius, affiliation.ValueRO.Color);
                commands.DestroyEntity(entity);
            }

            if (match.Running)
            foreach (var (launcher, pose, affiliation) in SystemAPI.Query<RefRW<MortarLauncher>,
                         RefRO<LocalTransform>, RefRO<ColorAffiliation>>())
            {
                ref var gun = ref launcher.ValueRW;
                gun.Delay -= SystemAPI.Time.DeltaTime;
                if (gun.Delay > 0 || affiliation.ValueRO.Color == AffiliationColor.Neutral) continue;
                if (!BuildingPaintSupply.Spend(EntityManager, pose.ValueRO.Position.xy, affiliation.ValueRO.Color,
                        gun.PaintCost, ref field)) continue;

                float angle = random.NextFloat(-0.55f, 0.55f);
                var direction = BuildingPaintSupply.Forward(math.mul(pose.ValueRO.Rotation, quaternion.RotateZ(angle)));
                var target = pose.ValueRO.Position.xy + direction * random.NextFloat(gun.MinimumRange, gun.MaximumRange);
                var shell = commands.Instantiate(gun.ShellPrefab);
                commands.SetComponent(shell, LocalTransform.FromPositionRotationScale(
                    new float3(pose.ValueRO.Position.xy, -0.35f), quaternion.identity, 0.35f));
                commands.SetComponent(shell, new ColorAffiliation { Color = affiliation.ValueRO.Color });
                commands.SetComponent(shell, new MortarShell
                {
                    Start = pose.ValueRO.Position.xy, Target = target, Duration = gun.FlightTime,
                    Radius = gun.Radius, ArcHeight = gun.ArcHeight
                });
                gun.Delay = gun.Interval;
            }
            commands.Playback(EntityManager);
        }

        private static void PaintArea(PaintTerritory field, float2 target, float radius, AffiliationColor affiliation)
        {
            var color = affiliation == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red;
            var minimum = CellCoordinates.FromPosition(target - radius);
            var maximum = CellCoordinates.FromPosition(target + radius);
            for (int y = minimum.y; y <= maximum.y; y++)
            for (int x = minimum.x; x <= maximum.x; x++)
            {
                var cell = new int2(x, y);
                if (math.distancesq(CellCoordinates.Center(cell), target) <= radius * radius && field.CanPaint(cell, color))
                    field.Apply(cell, color);
            }
        }
    }
}

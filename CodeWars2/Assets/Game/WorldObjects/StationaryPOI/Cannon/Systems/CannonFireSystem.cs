using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Match;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Sprint2.WorldObjects.Cannon
{
    [DisableAutoCreation]
    public partial class CannonFireSystem : SystemBase
    {
        private const int AimAttempts = 10;
        private const float TurnSpeed = 5;
        private Random random = new Random(0xa83e4b29);

        protected override void OnCreate()
        {
            RequireForUpdate<MatchState>();
            RequireForUpdate<PhysicsWorldSingleton>();
            RequireForUpdate<CannonLauncher>();
            RequireForUpdate<ArenaCell>();
        }

        protected override void OnUpdate()
        {
            bool running = SystemAPI.GetSingleton<MatchState>().Running;
            float delta = SystemAPI.Time.DeltaTime;
            EntityManager.CompleteDependencyBeforeRO<PhysicsWorldSingleton>();
            var obstacles = new CannonObstacleQuery
            {
                Physics = SystemAPI.GetSingleton<PhysicsWorldSingleton>(),
                Walls = SystemAPI.GetBufferLookup<ArenaWallTriangle>(true),
                Objects = SystemAPI.GetComponentLookup<WorldObject>(true)
            };
            var transforms = SystemAPI.GetComponentLookup<LocalTransform>();

            using var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var (launcher, transform, affiliation, entity) in
                     SystemAPI.Query<RefRW<CannonLauncher>, RefRO<LocalTransform>, RefRO<ColorAffiliation>>().WithEntityAccess())
            {
                ref var gun = ref launcher.ValueRW;
                var pose = transform.ValueRO;
                gun.RecoilAge += delta;
                if (gun.Owner != affiliation.ValueRO.Color)
                {
                    gun.Owner = affiliation.ValueRO.Color;
                    gun.Delay = 0;
                    gun.ShotsLeft = 0;
                }

                if (running && gun.Owner != AffiliationColor.Neutral)
                    UpdateBurst(commands, obstacles, entity, pose, delta, ref gun);

                PoseTurret(transforms, gun);
            }

            commands.Playback(EntityManager);
        }

        private void UpdateBurst(EntityCommandBuffer commands, CannonObstacleQuery obstacles, Entity source,
            LocalTransform pose, float delta, ref CannonLauncher gun)
        {
            gun.Delay -= delta;
            if (gun.Delay > 0) return;

            if (gun.ShotsLeft == 0)
            {
                if (!ChooseAim(obstacles, source, pose, ref gun))
                {
                    gun.Delay = gun.BurstInterval;
                    return;
                }
                gun.ShotsLeft = gun.BurstSize;
            }

            float turn = TurnSpeed * delta;
            float difference = gun.TargetAngle - gun.Angle;
            gun.Angle += math.clamp(difference, -turn, turn);
            if (math.abs(difference) > turn) return;

            float2 direction = Direction(pose, gun.Angle);
            var muzzle = Muzzle(pose, gun, direction);
            var zone = FindSourceZone(source);
            var bullet = commands.Instantiate(gun.PaintDrop);
            commands.SetComponent(bullet, LocalTransform.FromPositionRotationScale(new float3(muzzle, -0.24f), quaternion.identity, 0.25f));
            commands.AddComponent(bullet, new ColorAffiliation { Color = gun.Owner });
            commands.AddComponent(bullet, new CannonShot
            {
                Source = source,
                PaintDrop = gun.PaintDrop,
                SourceMinimum = ZoneBounds.Minimum(pose.Position.xy, CellCoordinates.BuildingSide),
                SourceZoneMinimum = zone.Minimum,
                SourceZoneSide = zone.SideCells,
                Color = gun.Owner == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red,
                Velocity = direction * gun.ShotSpeed
            });

            gun.ShotsLeft--;
            gun.Delay = gun.ShotsLeft > 0 ? gun.ShotInterval : gun.BurstInterval;
            gun.Fired = true;
            gun.RecoilAge = 0;
        }

        private BuildingZone FindSourceZone(Entity source)
        {
            foreach (var (point, zone) in SystemAPI.Query<RefRO<SpawnPoint>, RefRO<BuildingZone>>())
                if (point.ValueRO.SpawnedEntity == source) return zone.ValueRO;

            return default;
        }

        private bool ChooseAim(CannonObstacleQuery obstacles, Entity source, LocalTransform pose, ref CannonLauncher gun)
        {
            for (int i = 0; i < AimAttempts; i++)
            {
                float angle = random.NextFloat(-gun.AimSpread, gun.AimSpread);
                float2 direction = Direction(pose, angle);
                var muzzle = Muzzle(pose, gun, direction);
                if (obstacles.Cast(source, pose.TransformPoint(gun.TurretRest).xy,
                    muzzle + direction * gun.WallClearance, out _)) continue;

                gun.TargetAngle = angle;
                return true;
            }
            return false;
        }

        private static float2 Direction(LocalTransform pose, float angle)
            => math.rotate(math.mul(pose.Rotation, quaternion.RotateZ(angle)), new float3(0, -1, 0)).xy;

        private static float2 Muzzle(LocalTransform pose, in CannonLauncher gun, float2 direction)
            => pose.TransformPoint(gun.TurretRest).xy + direction * gun.MuzzleDistance;

        private static void PoseTurret(ComponentLookup<LocalTransform> transforms, in CannonLauncher gun)
        {
            float age = gun.RecoilAge;
            float envelope = gun.Fired ? math.saturate(1 - age / 0.18f) : 0;
            float shake = math.sin(age * 108) * envelope;
            var turret = transforms[gun.Turret];
            turret.Position = gun.TurretRest + new float3(shake * 0.035f, 0, 0);
            turret.Rotation = quaternion.RotateZ(gun.Angle + shake * 0.04f);
            transforms[gun.Turret] = turret;

            var barrel = transforms[gun.Barrel];
            barrel.Position = gun.BarrelRest + new float3(0, envelope * envelope * 0.23f, 0);
            transforms[gun.Barrel] = barrel;
        }
    }
}

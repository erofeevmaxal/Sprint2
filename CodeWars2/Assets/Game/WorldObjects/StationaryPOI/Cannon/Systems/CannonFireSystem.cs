using Sprint2.Affiliation;
using Sprint2.Arena;
using Sprint2.Arena.Cells;
using Sprint2.Arena.Spawning;
using Sprint2.Arena.Zones;
using Sprint2.Match;
using Sprint2.WorldObjects.Paint;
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
        private Random popupRandom = new Random(0x2bf148c5);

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
            PaintTerritory field = null;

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
                    UpdateBurst(commands, obstacles, entity, pose, delta, ref gun, ref field);

                PoseTurret(transforms, gun);
            }

            commands.Playback(EntityManager);
        }

        private void UpdateBurst(EntityCommandBuffer commands, CannonObstacleQuery obstacles, Entity source,
            LocalTransform pose, float delta, ref CannonLauncher gun, ref PaintTerritory field)
        {
            gun.Delay -= delta;

            if (gun.ShotsLeft == 0)
            {
                if (gun.Delay > 0) return;
                if (!ChooseAim(obstacles, source, pose, ref gun))
                {
                    gun.Delay = gun.BurstInterval;
                    return;
                }
                gun.ShotsLeft = gun.BurstSize;
                AimNextShot(obstacles, source, pose, ref gun);
            }

            float turn = TurnSpeed * delta;
            float difference = gun.TargetAngle - gun.Angle;
            gun.Angle += math.clamp(difference, -turn, turn);
            if (gun.Delay > 0 || math.abs(difference) > turn) return;

            var minimum = ZoneBounds.Minimum(pose.Position.xy, CellCoordinates.BuildingSide);
            field ??= new PaintTerritory(EntityManager);
            var paintSource = PaintConnection.FindAvailableSource(EntityManager, minimum, gun.Owner,
                field.Colors, gun.PaintPerShot, CellCoordinates.BuildingSide);
            if (paintSource == Entity.Null)
            {
                gun.ShotsLeft = 0;
                gun.Delay = gun.BurstInterval;
                return;
            }

            var supply = EntityManager.GetComponentData<PaintSource>(paintSource);
            supply.Amount -= gun.PaintPerShot;
            EntityManager.SetComponentData(paintSource, supply);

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
                SourceMinimum = minimum,
                SourceZoneMinimum = zone.Minimum,
                SourceZoneSide = zone.SideCells,
                Color = gun.Owner == AffiliationColor.Blue ? TerritoryOwner.Blue : TerritoryOwner.Red,
                Velocity = direction * gun.ShotSpeed
            });
            SpawnPaintCostPopup(commands, pose.Position, gun);

            gun.ShotsLeft--;
            gun.Delay = gun.ShotsLeft > 0 ? gun.ShotInterval : gun.BurstInterval;
            if (gun.ShotsLeft > 0) AimNextShot(obstacles, source, pose, ref gun);
            gun.Fired = true;
            gun.RecoilAge = 0;
        }

        private void SpawnPaintCostPopup(EntityCommandBuffer commands, float3 position, in CannonLauncher gun)
        {
            if (gun.PaintCostPopup == Entity.Null) return;

            float horizontal = math.lerp(-0.85f, 0.85f, ShotProgress(gun));
            position += new float3(horizontal + popupRandom.NextFloat(-0.16f, 0.16f),
                popupRandom.NextFloat(1, 1.22f), -0.35f);

            var popup = commands.Instantiate(gun.PaintCostPopup);
            commands.SetComponent(popup, LocalTransform.FromPosition(position));
            commands.AddComponent(popup, new CannonPaintCostPopup { Amount = gun.PaintPerShot });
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
                if (!IsAimClear(obstacles, source, pose, gun, angle)) continue;

                gun.BurstAngle = angle;
                return true;
            }
            return false;
        }

        private static void AimNextShot(CannonObstacleQuery obstacles, Entity source, LocalTransform pose,
            ref CannonLauncher gun)
        {
            float angle = gun.BurstAngle + math.lerp(-gun.BurstSpread, gun.BurstSpread, ShotProgress(gun));
            gun.TargetAngle = IsAimClear(obstacles, source, pose, gun, angle) ? angle : gun.BurstAngle;
        }

        private static float ShotProgress(in CannonLauncher gun)
            => gun.BurstSize > 1 ? (gun.BurstSize - gun.ShotsLeft) / (gun.BurstSize - 1f) : 0.5f;

        private static bool IsAimClear(CannonObstacleQuery obstacles, Entity source, LocalTransform pose,
            in CannonLauncher gun, float angle)
        {
            float2 direction = Direction(pose, angle);
            var muzzle = Muzzle(pose, gun, direction);
            return !obstacles.Cast(source, pose.TransformPoint(gun.TurretRest).xy,
                muzzle + direction * gun.WallClearance, out _);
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

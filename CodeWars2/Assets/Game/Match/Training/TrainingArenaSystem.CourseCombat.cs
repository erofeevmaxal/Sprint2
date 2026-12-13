using Sprint2.Arena.Cells;
using Sprint2.Robots.Shooting;
using Sprint2.WorldObjects.Combat;
using Unity.Transforms;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Match
{
    public partial class TrainingArenaSystem
    {
        private bool CheckTank(ref TrainingArena arena, ref CourseObservation proof, float2 pose)
        {
            var tile = CellCoordinates.FromPosition(pose);
            if (tile.x >= -3 && !proof.Trail)
            {
                foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
                    if (cell.ValueRO.Coordinate.Equals(tile) && owner.ValueRO.Value == TerritoryOwner.Blue)
                    {
                        proof.Trail = true;
                        break;
                    }
            }
            proof.Shielded = EntityManager.GetComponentData<TrainingArmor>(arena.Shooter).Blocked;
            bool arrived = arena.HasDestination && Near(pose, arena.Destination, 0.12f);
            if (proof.Trail && arrived && !proof.Shielded && SystemAPI.Time.ElapsedTime >= proof.NextShot)
            {
                AimTrialGun(arena, pose, fromSide: false);
                FireTrialShot(arena.Enemy, ref proof);
            }
            if (!proof.Trail || !proof.Shielded)
            {
                arena.StageProgress = proof.Trail ? 1 : 0;
                return false;
            }

            // Give the player time to inspect the intact shield before a second, lateral shot.
            if (arena.StageProgress < 2)
            {
                arena.StageProgress = 2;
                arena.WaitingForContact = true;
            }
            if (arena.WaitingForContact)
            {
                if (!arena.ContactRequested) return false;
                arena.WaitingForContact = arena.ContactRequested = false;
                AimTrialGun(arena, pose, fromSide: true);
                proof.FlankStartHealth = EntityManager.GetComponentData<CombatHealth>(arena.Shooter).Current;
                FireTrialShot(arena.Enemy, ref proof);
                return false;
            }
            var hp = EntityManager.GetComponentData<CombatHealth>(arena.Shooter);
            arena.RoleMeasure = proof.FlankStartHealth - hp.Current;
            if (arena.RoleMeasure > 0) return true;
            if (SystemAPI.Time.ElapsedTime >= proof.NextShot) FireTrialShot(arena.Enemy, ref proof);
            return false;
        }

        private void AimTrialGun(TrainingArena arena, float2 pose, bool fromSide)
        {
            var facing = EntityManager.GetComponentData<LocalTransform>(arena.Shooter).Rotation;
            float2 forward = math.rotate(facing, new float3(0, -1, 0)).xy;
            float2 offset = fromSide ? new float2(-forward.y, forward.x) : forward;
            var gun = EntityManager.GetComponentData<LocalTransform>(arena.Enemy);
            gun.Position.xy = pose + offset * 3.5f;
            gun.Rotation = quaternion.RotateZ(math.atan2(-offset.x, offset.y));
            EntityManager.SetComponentData(arena.Enemy, gun);
        }

        private void FireTrialShot(Entity gun, ref CourseObservation proof)
        {
            var attack = EntityManager.GetComponentData<RobotAttack>(gun);
            attack.FireRequested = true;
            EntityManager.SetComponentData(gun, attack);
            proof.NextShot = SystemAPI.Time.ElapsedTime + 1.2;
        }

        private bool ClockLanePainted()
        {
            foreach (var (cell, owner) in SystemAPI.Query<RefRO<ArenaCell>, RefRO<CellOwner>>())
            {
                var coordinate = cell.ValueRO.Coordinate;
                if (!cell.ValueRO.Blocked && coordinate.x >= 0 && coordinate.y == 0 && owner.ValueRO.Value == TerritoryOwner.Blue)
                    return true;
            }
            return false;
        }
    }
}

using Sprint2.Affiliation;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.WorldObjects.Cannon
{
    public struct CannonLauncher : IComponentData
    {
        public Entity PaintDrop;
        public Entity PaintCostPopup;
        public Entity Turret;
        public Entity Barrel;
        public float3 TurretRest;
        public float3 BarrelRest;
        public float AimSpread;
        public float BurstSpread;
        public float WallClearance;
        public float MuzzleDistance;
        public float ShotSpeed;
        public float MinimumRange;
        public float MaximumRange;
        public bool Enabled;
        public float ShotInterval;
        public float BurstInterval;
        public int BurstSize;
        public int PaintPerShot;

        public AffiliationColor Owner;
        public float Angle;
        public float BurstAngle;
        public float TargetAngle;
        public float Delay;
        public float RecoilAge;
        public int ShotsLeft;
        public bool Fired;
    }
}

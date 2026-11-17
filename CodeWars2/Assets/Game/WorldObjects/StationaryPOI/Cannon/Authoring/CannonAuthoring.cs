using Sprint2.Affiliation;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.WorldObjects.Cannon
{
    public sealed class CannonAuthoring : MonoBehaviour
    {
        public Transform Turret;
        public Transform Barrel;
        public GameObject PaintDrop;
        public GameObject PaintCostPopup;

        [Range(0, 90)] public float AimSpreadDegrees = 32;
        [Range(0, 20)] public float BurstSpreadDegrees = 8;
        [Min(0)] public float WallClearance = 4.5f;
        [Min(0)] public float MuzzleDistance = 1;
        [Min(1)] public float ShotSpeed = 17;
        [Min(0.1f)] public float MinimumRange = 3;
        [Min(0.1f)] public float MaximumRange = 12;
        [Min(0.01f)] public float ShotInterval = 0.13f;
        [Min(0.01f)] public float BurstInterval = 1.3f;
        [Min(1)] public int BurstSize = 3;
        [Min(1)] public int PaintPerShot = 5;

        private sealed class CannonBaker : Baker<CannonAuthoring>
        {
            public override void Bake(CannonAuthoring authoring)
            {
                if (authoring.Turret == null || authoring.Barrel == null || authoring.PaintDrop == null) return;
                DependsOn(authoring.Turret);
                DependsOn(authoring.Barrel);
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new CannonLauncher
                {
                    PaintDrop = GetEntity(authoring.PaintDrop, TransformUsageFlags.Dynamic),
                    PaintCostPopup = authoring.PaintCostPopup == null ? Entity.Null :
                        GetEntity(authoring.PaintCostPopup, TransformUsageFlags.Dynamic),
                    Turret = GetEntity(authoring.Turret, TransformUsageFlags.Dynamic),
                    Barrel = GetEntity(authoring.Barrel, TransformUsageFlags.Dynamic),
                    TurretRest = authoring.Turret.localPosition,
                    BarrelRest = authoring.Barrel.localPosition,
                    AimSpread = math.radians(authoring.AimSpreadDegrees),
                    BurstSpread = math.radians(authoring.BurstSpreadDegrees),
                    WallClearance = authoring.WallClearance,
                    MuzzleDistance = authoring.MuzzleDistance,
                    ShotSpeed = authoring.ShotSpeed,
                    MinimumRange = math.max(0.1f, authoring.MinimumRange),
                    MaximumRange = math.max(authoring.MinimumRange, authoring.MaximumRange),
                    ShotInterval = authoring.ShotInterval,
                    BurstInterval = authoring.BurstInterval,
                    BurstSize = authoring.BurstSize,
                    PaintPerShot = math.max(1, authoring.PaintPerShot),
                    Owner = AffiliationColor.Neutral
                });
            }
        }
    }
}

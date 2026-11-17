using Unity.Entities;
using UnityEngine;

namespace Sprint2.WorldObjects.LaserCannon
{
    public sealed class LaserAuthoring : MonoBehaviour
    {
        public GameObject BeamPrefab;
        [Min(1)] public float Range = 18;
        [Min(0.01f)] public float Interval = 0.35f;
        [Min(0)] public float PaintCost = 3;
        [Min(0)] public float MuzzleDistance = 1.2f;

        private sealed class LaserBaker : Baker<LaserAuthoring>
        {
            public override void Bake(LaserAuthoring authoring)
            {
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new LaserLauncher
                {
                    BeamPrefab = GetEntity(authoring.BeamPrefab, TransformUsageFlags.Dynamic),
                    Range = authoring.Range,
                    Interval = authoring.Interval,
                    PaintCost = authoring.PaintCost,
                    MuzzleDistance = authoring.MuzzleDistance
                });
            }
        }
    }
}

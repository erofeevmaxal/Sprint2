using Unity.Entities;
using UnityEngine;

namespace Sprint2.WorldObjects.Discs
{
    public sealed class DiscLauncherAuthoring : MonoBehaviour
    {
        public GameObject FigurePrefab;
        [Min(0.01f)] public float Interval = 4;
        [Min(0)] public float PaintCost = 12;
        [Min(0)] public float Impulse = 600;
        [Min(0)] public float MuzzleDistance = 2;

        private sealed class DiscBaker : Baker<DiscLauncherAuthoring>
        {
            public override void Bake(DiscLauncherAuthoring authoring)
            {
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new DiscLauncher
                {
                    FigurePrefab = GetEntity(authoring.FigurePrefab, TransformUsageFlags.Dynamic),
                    Interval = authoring.Interval,
                    PaintCost = authoring.PaintCost,
                    Impulse = authoring.Impulse,
                    MuzzleDistance = authoring.MuzzleDistance
                });
            }
        }
    }
}

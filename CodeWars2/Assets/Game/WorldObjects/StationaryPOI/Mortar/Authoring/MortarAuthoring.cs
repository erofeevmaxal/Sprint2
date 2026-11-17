using Unity.Entities;
using UnityEngine;

namespace Sprint2.WorldObjects.Mortar
{
    public sealed class MortarAuthoring : MonoBehaviour
    {
        public GameObject ShellPrefab;
        [Min(0.01f)] public float Interval = 3;
        [Min(0)] public float PaintCost = 10;
        [Min(1)] public float MinimumRange = 6;
        [Min(1)] public float MaximumRange = 18;
        [Min(0.01f)] public float FlightTime = 1.2f;
        [Min(0)] public float Radius = 2.5f;
        [Min(0)] public float ArcHeight = 3;

        private sealed class MortarBaker : Baker<MortarAuthoring>
        {
            public override void Bake(MortarAuthoring authoring)
            {
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new MortarLauncher
                {
                    ShellPrefab = GetEntity(authoring.ShellPrefab, TransformUsageFlags.Dynamic),
                    Interval = authoring.Interval,
                    PaintCost = authoring.PaintCost,
                    MinimumRange = authoring.MinimumRange,
                    MaximumRange = Mathf.Max(authoring.MinimumRange, authoring.MaximumRange),
                    FlightTime = authoring.FlightTime,
                    Radius = authoring.Radius,
                    ArcHeight = authoring.ArcHeight
                });
            }
        }
    }
}

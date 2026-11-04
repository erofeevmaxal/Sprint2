using Unity.Entities;
using UnityEngine;

namespace Sprint2.WorldObjects.Paint
{
    public sealed class PaintSourceAuthoring : MonoBehaviour
    {
        public PaintSourceConfig Config;

        private sealed class SourceBaker : Baker<PaintSourceAuthoring>
        {
            public override void Bake(PaintSourceAuthoring authoring)
            {
                if (authoring.Config == null) return;
                DependsOn(authoring.Config);
                var config = authoring.Config;
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new PaintSource
                {
                    Amount = Mathf.Min(config.InitialPaint, config.Capacity),
                    Initial = Mathf.Min(config.InitialPaint, config.Capacity),
                    Capacity = config.Capacity,
                    RefillPerSecond = config.RefillPerSecond
                });
            }
        }
    }
}

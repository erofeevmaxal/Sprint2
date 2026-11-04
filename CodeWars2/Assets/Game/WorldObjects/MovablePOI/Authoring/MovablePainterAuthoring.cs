using Unity.Entities;
using UnityEngine;

namespace Sprint2.WorldObjects.MovablePOI
{
    public sealed class MovablePainterAuthoring : MonoBehaviour
    {
        public MovablePainterConfig Config;

        private sealed class PainterBaker : Baker<MovablePainterAuthoring>
        {
            public override void Bake(MovablePainterAuthoring authoring)
            {
                if (authoring.Config == null) return;
                DependsOn(authoring.Config);
                var config = authoring.Config;
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new MovablePainter
                {
                    PaintInterval = config.PaintInterval,
                    PaintCost = config.PaintCost,
                    CommandRadius = config.CommandRadius,
                    MaximumImpulse = config.MaximumImpulse
                });
            }
        }
    }
}

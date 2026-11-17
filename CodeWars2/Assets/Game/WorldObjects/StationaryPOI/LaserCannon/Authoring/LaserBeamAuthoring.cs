using Sprint2.Affiliation;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.WorldObjects.LaserCannon
{
    public sealed class LaserBeamAuthoring : MonoBehaviour
    {
        private sealed class BeamBaker : Baker<LaserBeamAuthoring>
        {
            public override void Bake(LaserBeamAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic | TransformUsageFlags.NonUniformScale);
                AddComponent(entity, new LaserBeam { TimeLeft = 0.12f });
                AddComponent<ColorAffiliation>(entity);
            }
        }
    }
}

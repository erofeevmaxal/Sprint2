using Sprint2.Affiliation;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Robots.Shooting
{
    public sealed class RobotBulletAuthoring : MonoBehaviour
    {
        private sealed class BulletBaker : Baker<RobotBulletAuthoring>
        {
            public override void Bake(RobotBulletAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent<RobotBullet>(entity);
                AddComponent<ColorAffiliation>(entity);
            }
        }
    }
}

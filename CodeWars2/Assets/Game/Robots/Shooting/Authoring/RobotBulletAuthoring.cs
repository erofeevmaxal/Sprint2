using Sprint2.Affiliation;
using Sprint2.WorldObjects.Paint;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Robots.Shooting
{
    public sealed class RobotBulletAuthoring : MonoBehaviour
    {
        public GameObject SplashPrefab;

        private sealed class BulletBaker : Baker<RobotBulletAuthoring>
        {
            public override void Bake(RobotBulletAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent(entity, new PaintProjectile
                {
                    SplashPrefab = GetEntity(authoring.SplashPrefab, TransformUsageFlags.Dynamic)
                });
                AddComponent<ColorAffiliation>(entity);
            }
        }
    }
}

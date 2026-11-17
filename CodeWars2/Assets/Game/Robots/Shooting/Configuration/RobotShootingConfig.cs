using UnityEngine;

namespace Sprint2.Robots.Shooting
{
    [CreateAssetMenu(menuName = "Sprint2/Robots/Shooting Config")]
    public sealed class RobotShootingConfig : ScriptableObject
    {
        public GameObject BulletPrefab;
        [Min(0.01f)] public float Cooldown = 0.5f;
        [Min(1)] public int DefaultRange = 5;
        [Min(1)] public int MaximumRange = 5;
        [Min(0.01f)] public float BulletSpeed = 12;
    }
}

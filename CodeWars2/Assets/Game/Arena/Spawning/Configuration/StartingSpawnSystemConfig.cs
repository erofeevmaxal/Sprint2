using UnityEngine;

namespace Sprint2.Arena.Spawning
{
    [CreateAssetMenu(menuName = "Sprint2/Arena/Starting Spawn System Config")]
    public sealed class StartingSpawnSystemConfig : ScriptableObject
    {
        [Min(0.01f)] public float SizeMultiplier = 1;
    }
}

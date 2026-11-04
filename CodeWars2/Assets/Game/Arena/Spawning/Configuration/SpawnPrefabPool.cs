using UnityEngine;

namespace Sprint2.Arena.Spawning
{
    [CreateAssetMenu(menuName = "Sprint2/Arena/Spawn Prefab Pool")]
    public sealed class SpawnPrefabPool : ScriptableObject
    {
        [Tooltip("Prefab type is read from WorldObjectAuthoring. Null entries are ignored.")]
        public GameObject[] Prefabs = System.Array.Empty<GameObject>();
    }
}

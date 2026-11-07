using UnityEngine;

namespace Sprint2.Arena.Zones
{
    [CreateAssetMenu(menuName = "Sprint2/Arena/Zone Config")]
    public sealed class ArenaZoneConfig : ScriptableObject
    {
        [Min(2), Tooltip("An even side keeps the zone centered on a 2x2 building.")]
        public int SideCells = 8;
        [Min(0.01f)] public float BorderWidth = 0.08f;
        public Mesh BorderMesh;
        public bool AlwaysOwnColor;

        private void OnValidate() => SideCells += SideCells % 2;
    }
}

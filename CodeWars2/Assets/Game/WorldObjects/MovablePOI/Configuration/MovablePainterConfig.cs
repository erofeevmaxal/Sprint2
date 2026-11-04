using UnityEngine;

namespace Sprint2.WorldObjects.MovablePOI
{
    [CreateAssetMenu(menuName = "Sprint2/Movable POI/Painter Config")]
    public sealed class MovablePainterConfig : ScriptableObject
    {
        [Min(0.01f)] public float PaintInterval = 0.1f;
        [Min(0)] public float PaintCost = 1;
        [Min(0)] public float CommandRadius = 3;
        [Min(0)] public float MaximumImpulse = 10;
    }
}

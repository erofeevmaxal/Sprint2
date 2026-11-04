using UnityEngine;

namespace Sprint2.WorldObjects.Paint
{
    [CreateAssetMenu(menuName = "Sprint2/Paint/Source Config")]
    public sealed class PaintSourceConfig : ScriptableObject
    {
        [Min(0)] public float Capacity = 100;
        [Min(0)] public float InitialPaint = 100;
        [Min(0)] public float RefillPerSecond = 5;
    }
}

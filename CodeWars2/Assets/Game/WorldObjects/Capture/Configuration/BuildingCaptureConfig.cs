using UnityEngine;

namespace Sprint2.WorldObjects.Capture
{
    [CreateAssetMenu(menuName = "Sprint2/Buildings/Capture Config")]
    public sealed class BuildingCaptureConfig : ScriptableObject
    {
        [Range(1, 100)] public int RequiredPercent = 70;
    }
}

using UnityEngine;

namespace Sprint2.Programming
{
    public sealed class MatchViewLayout : MonoBehaviour
    {
        public const float EditorWidth = 0.6f;

        public RectTransform SimulationPanel;
        private float appliedLeft = -1;

        public void Apply(float left)
        {
            if (Mathf.Approximately(left, appliedLeft)) return;
            appliedLeft = left;

            SimulationPanel.gameObject.SetActive(left < 1);
            SimulationPanel.anchorMin = new Vector2(left, 0);
            SimulationPanel.anchorMax = Vector2.one;
            SimulationPanel.offsetMin = SimulationPanel.offsetMax = Vector2.zero;
        }
    }
}

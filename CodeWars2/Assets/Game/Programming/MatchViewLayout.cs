using UnityEngine;

namespace Sprint2.Programming
{
    public sealed class MatchViewLayout : MonoBehaviour
    {
        public const float EditorWidth = 0.5f;

        private Camera gameCamera;
        private Rect originalRect;
        private bool originallyEnabled;
        private float appliedLeft = -1;

        private void Awake()
        {
            gameCamera = Camera.main;
            originalRect = gameCamera.rect;
            originallyEnabled = gameCamera.enabled;
        }

        public void Apply(float left)
        {
            if (Mathf.Approximately(left, appliedLeft)) return;
            appliedLeft = left;

            gameCamera.enabled = left < 1;
            gameCamera.rect = new Rect(left, 0, Mathf.Max(0.001f, 1 - left), 1);
        }

        private void OnDestroy()
        {
            if (gameCamera == null) return;
            gameCamera.rect = originalRect;
            gameCamera.enabled = originallyEnabled;
        }
    }
}

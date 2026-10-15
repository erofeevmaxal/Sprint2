using Sprint2.Board;
using UnityEngine;

namespace Sprint2.Programming
{
    public sealed class MatchViewLayout : MonoBehaviour
    {
        public const float EditorWidth = 0.5f;
        public const float SidebarWidth = 0.20f;
        public float TileStep = 1.15f;

        private Camera boardCamera;
        private Rect originalRect;
        private float originalSize;
        private bool originallyEnabled;
        private float appliedLeft = -1;
        private int screenWidth;
        private int screenHeight;
        private float appliedTileStep;

        private void Awake()
        {
            boardCamera = Camera.main;
            originalRect = boardCamera.rect;
            originalSize = boardCamera.orthographicSize;
            originallyEnabled = boardCamera.enabled;
        }

        public void Apply(float left)
        {
            if (Mathf.Approximately(left, appliedLeft) && screenWidth == Screen.width &&
                screenHeight == Screen.height && Mathf.Approximately(TileStep, appliedTileStep)) return;
            appliedLeft = left;
            screenWidth = Screen.width;
            screenHeight = Screen.height;
            appliedTileStep = TileStep;

            float width = Mathf.Max(0.001f, 1 - SidebarWidth - left);
            boardCamera.enabled = left < 1;
            boardCamera.rect = new Rect(left, 0, width, 1);
            float aspect = Screen.width * width / Screen.height;
            float halfBoard = ((BoardLayout.Width - 1) * TileStep + 1) * 0.5f + 0.08f;
            boardCamera.orthographicSize = halfBoard / Mathf.Min(1, aspect);
        }

        private void OnDestroy()
        {
            if (boardCamera == null) return;
            boardCamera.rect = originalRect;
            boardCamera.orthographicSize = originalSize;
            boardCamera.enabled = originallyEnabled;
        }
    }
}

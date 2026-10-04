using Sprint2.Board;
using UnityEngine;

namespace Sprint2.Programming
{
    public sealed class MatchViewLayout : MonoBehaviour
    {
        public const float EditorWidth = 0.48f;
        public const float SidebarWidth = 0.20f;
        public float TileStep = 1.15f;

        private Camera boardCamera;
        private Rect originalRect;
        private float originalSize;

        private void Awake()
        {
            boardCamera = Camera.main;
            originalRect = boardCamera.rect;
            originalSize = boardCamera.orthographicSize;
        }

        public void Apply(bool editorVisible)
        {
            float left = editorVisible ? EditorWidth : 0;
            float width = 1 - SidebarWidth - left;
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
        }
    }
}

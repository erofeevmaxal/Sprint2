using UnityEngine;

namespace Sprint2.Programming
{
    public sealed class NativeWorkspaceLayout : MonoBehaviour
    {
        public RectTransform Workspace;
        public float Scale = 0.65f;

        private void OnEnable() => Resize();
        private void OnRectTransformDimensionsChange() => Resize();

        private void Resize()
        {
            if (Workspace == null) return;
            Workspace.localScale = Vector3.one * Scale;
            Workspace.sizeDelta = ((RectTransform)transform).rect.size / Scale;
        }
    }
}

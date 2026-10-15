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
            var scale = Vector3.one * Scale;
            var size = ((RectTransform)transform).rect.size / Scale;
            if (Workspace.localScale != scale) Workspace.localScale = scale;
            if (Workspace.sizeDelta != size) Workspace.sizeDelta = size;
        }
    }
}

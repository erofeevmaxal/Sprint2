using UnityEngine;

namespace Sprint2.Programming
{
    public sealed class ProgrammingMenu : MonoBehaviour
    {
        public NativeProgrammingEditor Editor;
        public ProgrammingSplitter Splitter;

        private MatchViewLayout viewLayout;

        private void Start()
        {
            viewLayout = GetComponent<MatchViewLayout>();
            Editor.Initialize();
            ApplyLayout();
        }

        private void Update() => ApplyLayout();

        private void ApplyLayout()
        {
            Splitter.Apply();
            viewLayout.Apply(Splitter.Position);
            Editor.gameObject.SetActive(Splitter.Position > 0);
        }
    }
}

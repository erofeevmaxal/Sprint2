using UnityEngine;

namespace Sprint2.Programming
{
    public sealed partial class NativeProgrammingEditor
    {
        private bool helpInputBlocked;
        private int helpReleasedAt = -1;
        internal bool HelpInputBlocked => helpInputBlocked || Time.frameCount <= helpReleasedAt;

        internal void SetHelpInputBlocked(bool blocked)
        {
            if (helpInputBlocked && !blocked) helpReleasedAt = Time.frameCount;
            helpInputBlocked = blocked;
            if (blocked) CloseProgramMenu();
            ApplyEditing();
        }
    }
}

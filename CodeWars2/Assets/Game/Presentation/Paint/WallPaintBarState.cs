using UnityEngine;

namespace Sprint2.Presentation.Paint
{
    internal sealed class WallPaintBarState
    {
        internal int Blue;
        internal int Red;
        internal int Capacity;
        internal float VisibleUntil = float.NegativeInfinity;
        internal float Alpha;
        internal Vector2 Anchor;
        internal bool OnScreen;
    }
}

using UnityEngine;

namespace Sprint2.Presentation.Paint
{
    internal sealed class WallPaintBarState
    {
        internal float Blue;
        internal float Red;
        internal int Capacity;
        internal float VisibleUntil = float.NegativeInfinity;
        internal float Alpha;
        internal Vector2 Anchor;
        internal bool OnScreen;
    }
}

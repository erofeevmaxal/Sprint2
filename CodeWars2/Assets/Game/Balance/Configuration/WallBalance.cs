using System;

namespace Sprint2.Balance
{
    [Serializable]
    public sealed class WallBalance
    {
        public float Mass = 50f;
        public float AngularDamping = 6f;
        public int PaintCapacity = 10;
    }
}

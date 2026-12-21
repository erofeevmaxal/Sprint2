using System;

namespace Sprint2.Balance
{
    [Serializable]
    public sealed class WallBalance
    {
        public WallPhysicsBalance Physics = new();
        public int PaintCapacity = 10;
    }

    [Serializable]
    public sealed class WallPhysicsBalance
    {
        public float Mass = 50f;
        public float LinearDamping = 1f;
        public float AngularDamping = 6f;
        public float Friction = 0.5f;
        public float Restitution = 0f;
    }
}

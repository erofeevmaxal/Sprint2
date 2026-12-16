using System;

namespace Sprint2.Balance
{
    [Serializable]
    public sealed class BaseBalance
    {
        public float BaseHealth = 250f;
        // Zero gives each team its half of the field. Positive sizes seed a square around the base.
        public int StartingTerritorySide;
    }
}

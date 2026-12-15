using System;
using Sprint2.Affiliation;
using Unity.Entities;

namespace Sprint2.WorldObjects.Walls
{
    public struct WallPaint : IComponentData
    {
        public int Capacity;
        public int Blue;
        public int Red;

        public AffiliationColor Color => Blue > 0 ? AffiliationColor.Blue :
            Red > 0 ? AffiliationColor.Red : AffiliationColor.Neutral;

        public bool IsFullOf(AffiliationColor color) => Capacity > 0 && Color == color &&
            (Blue == Capacity || Red == Capacity);

        public AffiliationColor Add(AffiliationColor color, int amount = 1)
        {
            if (color == AffiliationColor.Neutral || amount <= 0) return Color;

            long balance = (long)Blue - Red + (color == AffiliationColor.Blue ? amount : -amount);
            Blue = (int)Math.Clamp(balance, 0, Capacity);
            Red = (int)Math.Clamp(-balance, 0, Capacity);
            return Color;
        }
    }
}

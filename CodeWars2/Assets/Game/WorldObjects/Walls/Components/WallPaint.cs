using Sprint2.Affiliation;
using Unity.Entities;

namespace Sprint2.WorldObjects.Walls
{
    public struct WallPaint : IComponentData
    {
        public int Capacity;
        public int Blue;
        public int Red;

        public AffiliationColor Add(AffiliationColor color, int amount = 1)
        {
            amount = System.Math.Max(1, amount);
            if (color == AffiliationColor.Blue && Blue < Capacity)
            {
                int added = System.Math.Min(amount, Capacity - Blue);
                Red = System.Math.Max(0, Red - System.Math.Max(0, Blue + Red + added - Capacity));
                Blue += added;
            }
            else if (color == AffiliationColor.Red && Red < Capacity)
            {
                int added = System.Math.Min(amount, Capacity - Red);
                Blue = System.Math.Max(0, Blue - System.Math.Max(0, Blue + Red + added - Capacity));
                Red += added;
            }

            if ((long)Blue * 100 >= (long)Capacity * 70) return AffiliationColor.Blue;
            if ((long)Red * 100 >= (long)Capacity * 70) return AffiliationColor.Red;
            return AffiliationColor.Neutral;
        }
    }
}

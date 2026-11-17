using Sprint2.Affiliation;
using Unity.Entities;

namespace Sprint2.WorldObjects.Walls
{
    public struct WallPaint : IComponentData
    {
        public int Capacity;
        public int Blue;
        public int Red;

        public AffiliationColor Add(AffiliationColor color)
        {
            if (color == AffiliationColor.Blue && Blue < Capacity)
            {
                if (Blue + Red >= Capacity) Red--;
                Blue++;
            }
            else if (color == AffiliationColor.Red && Red < Capacity)
            {
                if (Blue + Red >= Capacity) Blue--;
                Red++;
            }

            if ((long)Blue * 100 >= (long)Capacity * 70) return AffiliationColor.Blue;
            if ((long)Red * 100 >= (long)Capacity * 70) return AffiliationColor.Red;
            return AffiliationColor.Neutral;
        }
    }
}

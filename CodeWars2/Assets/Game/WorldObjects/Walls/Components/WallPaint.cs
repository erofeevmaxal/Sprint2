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

        public AffiliationColor Add(AffiliationColor color, int amount = 1)
        {
            if (color == AffiliationColor.Neutral || amount <= 0) return Color;

            long balance = (long)Blue - Red;
            balance += color == AffiliationColor.Blue ? amount : -amount;
            Blue = (int)System.Math.Clamp(balance, 0L, Capacity);
            Red = (int)System.Math.Clamp(-balance, 0L, Capacity);
            return Color;
        }

        public void SpendCell()
        {
            if (Blue > 0) Blue--;
            else if (Red > 0) Red--;
        }
    }
}

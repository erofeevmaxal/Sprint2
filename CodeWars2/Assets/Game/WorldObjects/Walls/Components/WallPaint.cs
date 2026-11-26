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
        public int CellsPerPaint;

        // Cells already painted using the current unit of paint.
        private int cellsSpent;
        private int Efficiency => Math.Max(1, CellsPerPaint);

        public float BlueAmount => Blue > 0 ? Blue - (float)cellsSpent / Efficiency : 0;
        public float RedAmount => Red > 0 ? Red - (float)cellsSpent / Efficiency : 0;

        public AffiliationColor Color => Blue > 0 ? AffiliationColor.Blue :
            Red > 0 ? AffiliationColor.Red : AffiliationColor.Neutral;

        public bool IsFullOf(AffiliationColor color) => Capacity > 0 && cellsSpent == 0 && (color switch
        {
            AffiliationColor.Blue => Blue == Capacity,
            AffiliationColor.Red => Red == Capacity,
            _ => false
        });

        public AffiliationColor Add(AffiliationColor color, int amount = 1)
        {
            if (color == AffiliationColor.Neutral || amount <= 0) return Color;

            int efficiency = Efficiency;
            long balance = ((long)Blue - Red) * efficiency;
            balance -= Math.Sign(balance) * cellsSpent;
            balance += (long)(color == AffiliationColor.Blue ? amount : -amount) * efficiency;
            long capacity = (long)Capacity * efficiency;
            balance = Math.Clamp(balance, -capacity, capacity);

            long remaining = Math.Abs(balance);
            int units = (int)((remaining + efficiency - 1) / efficiency);
            Blue = balance > 0 ? units : 0;
            Red = balance < 0 ? units : 0;
            cellsSpent = (int)((long)units * efficiency - remaining);
            return Color;
        }

        public void SpendCell()
        {
            if (Color == AffiliationColor.Neutral || ++cellsSpent < Efficiency) return;

            cellsSpent = 0;
            if (Blue > 0) Blue--;
            else Red--;
        }
    }
}

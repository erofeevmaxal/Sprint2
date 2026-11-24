using System;
using Sprint2.Affiliation;
using Sprint2.WorldObjects.Walls;

public static class WallPaintEfficiencyChecks
{
    public static string Run()
    {
        var paint = new WallPaint { Capacity = 10, CellsPerPaint = 2 };
        paint.Add(AffiliationColor.Blue, 10);

        for (int i = 0; i < 19; i++) paint.SpendCell();
        Check(paint.Color == AffiliationColor.Blue && paint.BlueAmount == 0.5f,
            "The last half unit should still be available after 19 cells.");
        paint.SpendCell();
        Check(paint.Color == AffiliationColor.Neutral, "The 20th cell should exhaust the charge.");

        paint.Add(AffiliationColor.Blue);
        paint.SpendCell();
        paint.Add(AffiliationColor.Red);
        Check(paint.RedAmount == 0.5f, "Enemy paint should cancel the remaining half unit.");
        paint.SpendCell();
        Check(paint.Color == AffiliationColor.Neutral, "The red half unit should paint one cell.");

        return "PASS: 10 paint covers 20 cells, and repainting preserves the fractional balance.";
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

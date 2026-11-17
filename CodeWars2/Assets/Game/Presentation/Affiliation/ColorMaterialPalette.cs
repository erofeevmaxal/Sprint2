using Sprint2.Affiliation;
using Unity.Mathematics;

namespace Sprint2.Presentation.Affiliation
{
    internal static class ColorMaterialPalette
    {
        internal static float4 Get(AffiliationColor color, bool grayNeutral) => color switch
        {
            AffiliationColor.Blue => new float4(0.45f, 0.53f, 0.9f, 1),
            AffiliationColor.Red => new float4(0.83f, 0.37f, 0.41f, 1),
            _ => grayNeutral ? new float4(0.55f, 0.55f, 0.55f, 1) : new float4(0.5f, 0.6f, 0.73f, 1)
        };
    }
}

using Sprint2.Arena.Cells;
using UnityEngine;

namespace Sprint2.Presentation.Arena
{
    public static class TerritoryPalette
    {
        public static Color Color(TerritoryOwner owner)
        {
            switch (owner)
            {
                case TerritoryOwner.Blue: return new Color32(55, 112, 170, 245);
                case TerritoryOwner.Red: return new Color32(171, 77, 88, 245);
                default: return UnityEngine.Color.clear;
            }
        }
    }
}

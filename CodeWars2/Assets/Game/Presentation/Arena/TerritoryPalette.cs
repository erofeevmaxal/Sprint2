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
                case TerritoryOwner.Blue: return new Color32(37, 101, 113, 230);
                case TerritoryOwner.Red: return new Color32(140, 67, 55, 230);
                default: return UnityEngine.Color.clear;
            }
        }
    }
}

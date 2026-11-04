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
                case TerritoryOwner.Blue: return new Color(0.22f, 0.65f, 1f, 0.9f);
                case TerritoryOwner.Red: return new Color(1f, 0.3f, 0.35f, 0.9f);
                default: return UnityEngine.Color.clear;
            }
        }
    }
}

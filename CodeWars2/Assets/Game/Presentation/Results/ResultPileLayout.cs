using UnityEngine;

namespace Sprint2.Presentation.Results
{
    public static class ResultPileLayout
    {
        public static Vector2 Position(int index, int count, int maximum, bool red, Rect bounds)
        {
            int seed = index * 397 + (red ? 7919 : 17);
            float spread = Mathf.Sqrt((float)count / Mathf.Max(1, maximum));
            float x = Sample(seed) * 2 - 1;
            float height = Mathf.Pow(1 - Mathf.Abs(x), 0.65f) * Sample(seed + 1031);
            return new Vector2(bounds.width * (red ? 0.255f : -0.255f) + x * bounds.width * 0.2f * spread,
                -bounds.height * 0.36f + height * bounds.height * 0.82f * spread);
        }

        public static float Angle(int index) => ((index * 137) % 71) - 35;

        public static float TileSize(int maximum, Rect bounds) =>
            Mathf.Clamp(Mathf.Sqrt(bounds.width * bounds.height * 0.28f / Mathf.Max(1, maximum)), 4, 22);

        private static float Sample(int seed)
        {
            uint value = unchecked((uint)seed * 747796405u + 2891336453u);
            value = ((value >> (int)((value >> 28) + 4)) ^ value) * 277803737u;
            return ((value >> 22) ^ value) / (float)uint.MaxValue;
        }
    }
}

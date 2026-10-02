using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Board
{
    public struct BoardSettings : IComponentData
    {
        public Entity PlayerPrefab;
        public float TileStep;
        public float Speed;
    }

    public static class BoardLayout
    {
        public const int Width = 12;
        public const int RouteTiles = 3;
        public const int SlotsPerRow = Width / RouteTiles;
        public const int Capacity = SlotsPerRow * SlotsPerRow;

        public static float3 Origin(int slot, float step)
        {
            float offset = (Width - 1) * step * 0.5f;
            return new float3((slot % SlotsPerRow) * RouteTiles * step - offset,
                0.3f, (slot / SlotsPerRow) * RouteTiles * step - offset);
        }
    }
}

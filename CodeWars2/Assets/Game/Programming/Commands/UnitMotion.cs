using Sprint2.Board;
using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Programming.Commands
{
    public struct UnitMotion : IComponentData
    {
        public int Round;
        public bool Active;
        public float Progress;
        public float3 From;
        public float3 To;
        public quaternion FromRotation;
        public quaternion ToRotation;
    }

    public static class GridCoordinates
    {
        public static GridPosition FromWorld(float3 position, float step)
        {
            float offset = (BoardLayout.Width - 1) * 0.5f;
            return new GridPosition((int)math.round(position.x / step + offset),
                (int)math.round(position.z / step + offset));
        }

        public static int2 Direction(int2 delta)
        {
            if (math.all(delta == 0)) return int2.zero;
            return math.abs(delta.x) >= math.abs(delta.y)
                ? new int2(math.sign(delta.x), 0) : new int2(0, math.sign(delta.y));
        }

        public static bool Inside(GridPosition cell) => cell.X >= 0 && cell.Y >= 0 &&
            cell.X < BoardLayout.Width && cell.Y < BoardLayout.Width;
    }
}

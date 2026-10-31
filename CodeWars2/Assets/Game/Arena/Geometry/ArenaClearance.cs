using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Arena
{
    public static class ArenaClearance
    {
        public static bool CanOccupy(float2 position, float radius,
            DynamicBuffer<ArenaOutlinePoint> outline, DynamicBuffer<ArenaWall> walls)
        {
            if (!IsInsideOutline(position, radius, outline))
                return false;

            foreach (var wall in walls)
            {
                float clearance = radius + wall.Radius;
                float distanceSquared = DistanceSquaredToSegment(position, wall.Start, wall.End);

                if (distanceSquared < clearance * clearance)
                    return false;
            }

            return true;
        }

        private static bool IsInsideOutline(float2 position, float radius, DynamicBuffer<ArenaOutlinePoint> outline)
        {
            bool isInside = false;
            float radiusSquared = radius * radius;

            for (int pointIndex = 0; pointIndex < outline.Length; pointIndex++)
            {
                int previousIndex = (pointIndex + outline.Length - 1) % outline.Length;
                float2 edgeStart = outline[pointIndex].Position;
                float2 edgeEnd = outline[previousIndex].Position;

                if (DistanceSquaredToSegment(position, edgeStart, edgeEnd) < radiusSquared)
                    return false;

                if (CrossesRayToRight(position, edgeStart, edgeEnd))
                    isInside = !isInside;
            }

            return isInside;
        }

        private static bool CrossesRayToRight(float2 position, float2 edgeStart, float2 edgeEnd)
        {
            bool startIsAbove = edgeStart.y > position.y;
            bool endIsAbove = edgeEnd.y > position.y;
            if (startIsAbove == endIsAbove)
                return false;

            float intersectionX = (edgeEnd.x - edgeStart.x) * (position.y - edgeStart.y)
                / (edgeEnd.y - edgeStart.y) + edgeStart.x;

            return position.x < intersectionX;
        }

        private static float DistanceSquaredToSegment(float2 point, float2 start, float2 end)
        {
            float2 direction = end - start;
            float lengthSquared = math.lengthsq(direction);

            if (lengthSquared == 0)
                return math.distancesq(point, start);

            float projection = math.dot(point - start, direction) / lengthSquared;
            float2 closestPoint = start + direction * math.saturate(projection);
            return math.distancesq(point, closestPoint);
        }
    }
}
